using System;
using System.Collections.Generic;

[Serializable] public class ObjMsg
{
    public int id;
    public string color;
    public float x, y, w, h;
}
[Serializable] public class ObjectsMsg { public ObjMsg[] objects; }

[Serializable]
public class GestureMsg
{
    public string hand;
    public string gesture;
}