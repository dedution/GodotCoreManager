using Godot;

public partial class DataSerializer : RefCounted
{
    private const string LogTag = "DataSerializer";

    public static byte[] Serialize(Variant data)
    {
        return GD.VarToBytes(data);
    }

    public static Variant Deserialize(byte[] bytes)
    {
        return bytes == null || bytes.Length == 0 ? default : GD.BytesToVar(bytes);
    }
}
