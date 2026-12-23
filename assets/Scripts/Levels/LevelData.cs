using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

public class LevelData
{
    // this will be used later to prevent editing in-game levels that are not meant to be edited
    public bool IsEditorFriendly { get; set; } = true;

    public List<LayerData> Layers { get; set; } = new();
    public List<ObjectData> Clones { get; set; } = new();
    public List<ObjectData> LevelMechanics { get; set; } = new();
    public List<ObjectData> Hazards { get; set; } = new();
    public OnOffAssetData OnOffs { get; set; } = new();
    public List<ObjectData> NPCs { get; set; } = new();
    public List<ObjectData> SemiSolidTiles { get; set; } = new();

    public static string Encode(object input)
    {
        string text = input.ToString() ?? "";

        // UTF8 -> binary string
        byte[] utf8Bytes = Encoding.UTF8.GetBytes(text);

        StringBuilder binary1 = new();

        foreach (byte b in utf8Bytes)
        {
            binary1.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
        }

        string r1 = binary1.ToString();

        // Binary string -> Base64
        string r2 = Convert.ToBase64String(
            Encoding.UTF8.GetBytes(r1)
        );

        // Base64 -> binary string
        byte[] base64Bytes = Encoding.UTF8.GetBytes(r2);

        StringBuilder binary2 = new();

        foreach (byte b in base64Bytes)
        {
            binary2.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
        }

        return binary2.ToString();
    }

    public static string Decode(string encoded)
    {
        // Binary string -> Base64 string
        byte[] base64Bytes = new byte[encoded.Length / 8];

        for (int i = 0; i < base64Bytes.Length; i++)
        {
            string chunk = encoded.Substring(i * 8, 8);
            base64Bytes[i] = Convert.ToByte(chunk, 2);
        }

        string base64 = Encoding.UTF8.GetString(base64Bytes);

        // Base64 -> binary string
        string binaryString = Encoding.UTF8.GetString(
            Convert.FromBase64String(base64)
        );

        // Binary string -> UTF8 bytes
        byte[] utf8Bytes = new byte[binaryString.Length / 8];

        for (int i = 0; i < utf8Bytes.Length; i++)
        {
            string chunk = binaryString.Substring(i * 8, 8);
            utf8Bytes[i] = Convert.ToByte(chunk, 2);
        }

        // UTF8 bytes -> original text
        return Encoding.UTF8.GetString(utf8Bytes);
    }

    public class LayerData
    {
        public string Name { get; set; } = "";
        public List<TileData> Tiles { get; set; } = new();
    }

    public class TileData
    {
        public int X { get; set; }
        public int Y { get; set; }

        public int SourceId { get; set; }

        public int AtlasX { get; set; }
        public int AtlasY { get; set; }

        public int Alternative { get; set; }
    }

    public class ObjectData
    {
        public string Type { get; set; } = "";

        public Godot.Vector2 Position { get; set; } = Godot.Vector2.Zero;
        public Godot.Collections.Dictionary<string, Variant> Properties { get; set; } = new();
        //remember, tag exportable properties with [ObjectDataField] attribute to make them locatable!

        public ObjectData(string type, Godot.Vector2 position)
        {
            this.Type = type;
            this.Position = position;
        }

        public bool HasProp(string propName)
        {
            return Properties.ContainsKey(propName);
        }

        public bool TryGetProp<[MustBeVariant] T>(string propName, out T value)
        {
            value = default;

            if (!Properties.TryGetValue(propName, out Variant prop))
            {
                DebugManager.Log($"Property '{propName}' does not exist in {Type}'s Object Data.", "LevelDataService", true, true);
                return false;
            }
            
            if (prop.VariantType != Variant.From(default(T)).VariantType)
            {
                DebugManager.Log($"Property '{propName}' is not of type {typeof(T).Name}.", "LevelDataService", true, true);
                return false;
            }

            value = prop.As<T>();
            return true;
        }


        public void SetProp(string propName, Variant value)
        {
            Properties[propName] = value;
        }

        public bool HasNoProps() => Properties.Count == 0;
    }

    // we can soon replace this with a generic ObjectData class with a property!!!!
    public class OnOffSwitchMasterData : ObjectData
    {
        public bool Opened { get; set; } = false;

        public OnOffSwitchMasterData(string type, Godot.Vector2 position, bool opened) : base(type, position)
        {
            Opened = opened;
        }
    }

    public class OnOffBlockData
    {
        public enum blockTypes
        {
            green,
            red
        }

        public blockTypes blockType { get; set; }

        public Godot.Vector2 Position { get; set; }

        public OnOffBlockData(blockTypes blockType, Godot.Vector2 Position)
        {
            this.blockType = blockType;
            this.Position = Position;
        }
    }

    public class OnOffAssetData
    {
        public bool State { get; set; }

        public OnOffSwitchMasterData OnOffSwitchMaster { get; set; }

        public List<ObjectData> OnOffSwitches { get; set; } = new();

        public List<OnOffBlockData> OnOffBlocks { get; set; } = new();
    }
}

public class VariantJsonConverter : JsonConverter<Variant>
{
    public override Variant Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using JsonDocument document = JsonDocument.ParseValue(ref reader);

        JsonElement root = document.RootElement;

        int variantType = root.GetProperty("VariantType").GetInt32();
        JsonElement obj = root.GetProperty("Obj");

        return (Variant.Type)variantType switch
        {
            Variant.Type.Int => Variant.From(obj.GetInt64()),
            Variant.Type.Float => Variant.From(obj.GetDouble()),
            Variant.Type.Bool => Variant.From(obj.GetBoolean()),
            Variant.Type.String => Variant.From(obj.GetString() ?? ""),
            _ => default
        };
    }

    public override void Write(Utf8JsonWriter writer, Variant value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("VariantType", (int)value.VariantType);

        writer.WritePropertyName("Obj");

        switch (value.VariantType)
        {
            case Variant.Type.Int:
                writer.WriteNumberValue(value.AsInt64());
                break;

            case Variant.Type.Float:
                writer.WriteNumberValue(value.AsDouble());
                break;

            case Variant.Type.Bool:
                writer.WriteBooleanValue(value.AsBool());
                break;

            case Variant.Type.String:
                writer.WriteStringValue(value.AsString());
                break;

            default:
                writer.WriteNullValue();
                break;
        }

        writer.WriteEndObject();
    }
}