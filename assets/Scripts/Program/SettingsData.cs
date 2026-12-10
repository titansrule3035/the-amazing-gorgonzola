using System;
using System.Reflection;
using FileAccess = Godot.FileAccess;

internal class SettingsData
{
    // accessed by program/shared
    public float MasterVolume { get; set; } = 1.0f;
    public float MusicVolume { get; set; } = 1.0f;
    public bool Fullscreen { get; set; } = true;

    // level editor
    // - window
    public bool ScrollingAssetsBG { get; set; } = true;
    public bool TransparentBG { get; set; } = false;
    public bool ParallaxBG { get; set; } = true;

    public SettingsData DeserializeFromJson()
    {
        var data = System.Text.Json.JsonSerializer.Deserialize<SettingsData>(Runtime.GetSettingsPath());
        if (data != null)
        {
            MasterVolume = data.MasterVolume;
            MusicVolume = data.MusicVolume;
            Fullscreen = data.Fullscreen;
            ScrollingAssetsBG = data.ScrollingAssetsBG;
            TransparentBG = data.TransparentBG;
            ParallaxBG = data.ParallaxBG;
        }

        return this;
    }

    public void SetValueToJson(string propertyName, object value)
    {
        try
        {
            string path = Runtime.GetSettingsPath();
            SettingsData data = null;

            if (FileAccess.FileExists(path))
            {
                string json = FileAccess.GetFileAsString(path);

                if (!string.IsNullOrWhiteSpace(json))
                {
                    try
                    {
                        data = System.Text.Json.JsonSerializer.Deserialize<SettingsData>(json);
                    }
                    catch (System.Text.Json.JsonException)
                    {
                        DebugManager.Log("Settings file is corrupted. Generating a new settings file.", "SettingsDeserializationService", true, true);
                    }
                }
            }

            data ??= new SettingsData();

            PropertyInfo property = data.GetType().GetProperty(propertyName);

            if (property == null || !property.CanWrite)
            {
                DebugManager.Log($"Unable to find writable setting \"{propertyName}\".", "SettingsDeserializationService", true, true);
                return;
            }

            property.SetValue(data, value);

            string updatedJson = System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });

            using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);

            if (file == null)
            {
                DebugManager.Log($"Unable to open settings file: {path}", "SettingsDeserializationService", true, true);
                return;
            }

            file.StoreString(updatedJson);
        }
        catch (Exception e)
        {
            DebugManager.Log($"Unable to save setting \"{propertyName}\": \n{e}", "SettingsDeserializationService", true, true);
        }
    }

    public object GetValueFromJson(string propertyName)
    {
        try
        {
            string path = Runtime.GetSettingsPath();

            if (!FileAccess.FileExists(path))
            {
                return null;
            }

            string json = FileAccess.GetFileAsString(path);

            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            SettingsData data = System.Text.Json.JsonSerializer.Deserialize<SettingsData>(json);

            if (data == null)
            {
                return null;
            }

            PropertyInfo property = data.GetType().GetProperty(propertyName);

            if (property != null && property.CanRead)
            {
                return property.GetValue(data);
            }

            return null;
        }
        catch (Exception e)
        {
            DebugManager.Log($"Unable to deserialize setting \"{propertyName}\": \n{e}", "SettingsDeserializationService", true, true);
            return null;
        }
    }
}