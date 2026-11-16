using System;
using System.Collections.Generic;

[Serializable] public class ObjMsg
{
    public int id;
    public string color;
    public float x, y, w, h;
}
[Serializable] public class MarkerMsg
{
    public string mode;
    public bool visible;
    public int id = -1;
    public float x, y;
    public float angle;
}
[Serializable] public class ObjectsMsg 
{ 
public ObjMsg[] objects;
public MarkerMsg marker;
}