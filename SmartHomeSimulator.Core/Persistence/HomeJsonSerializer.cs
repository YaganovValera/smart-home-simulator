using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Core.Persistence;

public class HomeJsonSerializer
{
    private const int SchemaVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic),
        AllowOutOfOrderMetadataProperties = true,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public string Serialize(SmartHome home)
    {
        ArgumentNullException.ThrowIfNull(home);
        var data = new HomeData(
            SchemaVersion,
            home.Id,
            home.Name,
            home.Rooms.Select(room => new RoomData(room.Id, room.Name, room.Devices.Select(ToData).ToArray()))
                .ToArray(),
            home.Automation.Rules.Select(ToData).ToArray());
        return JsonSerializer.Serialize(data, Options);
    }

    public SmartHome Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new JsonException("Файл конфигурации пуст.");
        }

        try
        {
            var data = JsonSerializer.Deserialize<HomeData>(json, Options)
                ?? throw new JsonException("Отсутствует конфигурация дома.");
            if (data.SchemaVersion != SchemaVersion)
            {
                throw new JsonException($"Версия формата {data.SchemaVersion} не поддерживается.");
            }

            return RestoreHome(data);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            throw new JsonException(exception.Message, exception);
        }
    }

    private static SmartHome RestoreHome(HomeData data)
    {
        var ids = new HashSet<Guid>();
        ValidateId(data.Id, ids);
        var home = new SmartHome(data.Id, data.Name);
        var devices = new Dictionary<Guid, Device>();

        foreach (var roomData in data.Rooms)
        {
            if (roomData is null)
            {
                throw new JsonException("В списке комнат есть пустой элемент.");
            }

            ValidateId(roomData.Id, ids);
            var room = new Room(roomData.Id, roomData.Name);
            home.AddRoom(room);
            foreach (var deviceData in roomData.Devices)
            {
                if (deviceData is null)
                {
                    throw new JsonException("В списке устройств есть пустой элемент.");
                }

                ValidateId(deviceData.Id, ids);
                var device = RestoreDevice(deviceData);
                devices.Add(device.Id, device);
                room.AddDevice(device);
            }
        }

        foreach (var ruleData in data.Rules)
        {
            if (ruleData is null)
            {
                throw new JsonException("В списке правил есть пустой элемент.");
            }

            ValidateId(ruleData.Id, ids);
            var rule = RestoreRule(ruleData, devices);
            if (!ruleData.IsEnabled)
            {
                rule.Disable();
            }

            home.Automation.AddRule(rule);
        }

        return home;
    }

    private static void ValidateId(Guid id, HashSet<Guid> ids)
    {
        if (id == Guid.Empty || !ids.Add(id))
        {
            throw new JsonException($"Пустой или повторяющийся идентификатор: {id}.");
        }
    }

    private static DeviceData ToData(Device device) => device switch
    {
        LightDevice light => new LightData(light.Id, light.Name, light.IsOn, light.Brightness),
        AirConditionerDevice air => new AirConditionerData(air.Id, air.Name, air.IsOn, air.TargetTemperature),
        TemperatureSensor sensor => new TemperatureSensorData(sensor.Id, sensor.Name, sensor.Temperature),
        MotionSensor sensor => new MotionSensorData(sensor.Id, sensor.Name, sensor.IsMotionDetected),
        _ => throw new InvalidOperationException($"Неизвестный тип устройства: {device.GetType().Name}.")
    };

    private static RuleData ToData(AutomationRule rule)
    {
        if (rule.Target is not Device target)
        {
            throw new InvalidOperationException("Цель правила должна быть устройством.");
        }

        return rule switch
        {
            TemperatureRule temperature => new TemperatureRuleData(rule.Id, rule.Name, rule.IsEnabled,
                rule.Action, rule.Source.Id, target.Id, temperature.Threshold, temperature.Comparison),
            MotionRule motion => new MotionRuleData(rule.Id, rule.Name, rule.IsEnabled, rule.Action,
                rule.Source.Id, target.Id, motion.ExpectedMotionState),
            _ => throw new InvalidOperationException($"Неизвестный тип правила: {rule.GetType().Name}.")
        };
    }

    private static Device RestoreDevice(DeviceData data)
    {
        switch (data)
        {
            case LightData lightData:
                var light = new LightDevice(lightData.Id, lightData.Name);
                light.SetBrightness(lightData.Brightness);
                if (lightData.IsOn)
                {
                    light.TurnOn();
                }

                return light;
            case AirConditionerData airData:
                var air = new AirConditionerDevice(airData.Id, airData.Name);
                air.SetTargetTemperature(airData.TargetTemperature);
                if (airData.IsOn)
                {
                    air.TurnOn();
                }

                return air;
            case TemperatureSensorData temperatureData:
                var temperature = new TemperatureSensor(temperatureData.Id, temperatureData.Name);
                temperature.SetTemperature(temperatureData.Temperature);
                return temperature;
            case MotionSensorData motionData:
                var motion = new MotionSensor(motionData.Id, motionData.Name);
                motion.SetMotionDetected(motionData.IsMotionDetected);
                return motion;
            default:
                throw new JsonException("Неизвестный тип устройства.");
        }
    }

    private static AutomationRule RestoreRule(RuleData data, Dictionary<Guid, Device> devices)
    {
        if (!devices.TryGetValue(data.SourceId, out var source) || !devices.TryGetValue(data.TargetId, out var target))
        {
            throw new JsonException($"Устройство правила «{data.Name}» не найдено.");
        }

        if (target is not ISwitchable switchable)
        {
            throw new JsonException($"Цель правила «{data.Name}» не поддерживает управление питанием.");
        }

        return (data, source) switch
        {
            (TemperatureRuleData rule, TemperatureSensor sensor) => new TemperatureRule(rule.Id, rule.Name,
                sensor, rule.Threshold, rule.Comparison, switchable, rule.Action),
            (MotionRuleData rule, MotionSensor sensor) => new MotionRule(rule.Id, rule.Name,
                sensor, rule.ExpectedMotionState, switchable, rule.Action),
            _ => throw new JsonException($"Тип датчика несовместим с правилом «{data.Name}».")
        };
    }
}
