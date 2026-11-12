using System;

[Serializable] public class ObjMsg
{
    public int id;
    public string color;
    public float x, y, w, h;
}

[Serializable] public class MarkerMsg
{
    public string mode;      // "play" | "move" | "none"
    public bool visible;
    public int id = -1;
    public float x, y;
    public float angle;      // degrees, counter-clockwise, 0 = upright
}

[Serializable] public class ObjectsMsg
{
    public MarkerMsg marker;
    public ObjMsg[] objects;
}