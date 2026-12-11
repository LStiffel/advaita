using UnityEngine;
using System.Collections.Generic;

public class DoorManager : MonoBehaviour
{
    public Door[] doors;
    void Start()
    {

    }

    void Update()
    {

    }

    public void OpenDoor(int index)
    {
        if (index < doors.Length && doors[index] != null)
        {
            doors[index].OpenDoor();
        }
    }

    public void CloseDoor(int index)
    {
        if (index < doors.Length && doors[index] != null)
        {
            doors[index].CloseDoor();
        }
    }
}
