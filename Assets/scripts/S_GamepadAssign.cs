using UnityEngine;
using UnityEngine.InputSystem;

public class S_GamepadAssign : MonoBehaviour
{
    [SerializeField, Range(1, 2)]
    private int controllerNumber = 1;

    public int ControllerNumber => controllerNumber;

    private static readonly Gamepad[] controllerSlots = new Gamepad[2];

    public Gamepad Assigned { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetControllerSlots()
    {
        System.Array.Clear(controllerSlots, 0, controllerSlots.Length);
    }

    private void Update()
    {
        Assigned = ResolveAssignedGamepad();
    }

    public Gamepad GetAssignedGamepad()
    {
        Assigned = ResolveAssignedGamepad();
        return Assigned;
    }

    private Gamepad ResolveAssignedGamepad()
    {
        foreach (Gamepad pad in Gamepad.all)
        {
            if (System.Array.IndexOf(controllerSlots, pad) >= 0)
                continue;

            for (int i = 0; i < controllerSlots.Length; i++)
            {
                if (controllerSlots[i] == null || !controllerSlots[i].added)
                {
                    controllerSlots[i] = pad;
                    break;
                }
            }
        }

        int slot = controllerNumber - 1;
        if (slot < 0 || slot >= controllerSlots.Length)
            return null;

        Gamepad assigned = controllerSlots[slot];
        if (assigned == null || !assigned.added)
            return null;

        if (!assigned.enabled)
            InputSystem.EnableDevice(assigned);

        return assigned;
    }
}
