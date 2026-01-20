using UnityEngine;
using UnityEngine.InputSystem;

public class RumbleTest : MonoBehaviour
{
    public float lowFreq = 0.5f;   // vibração baixa
    public float highFreq = 1f;    // vibração alta
    public float duration = 0.5f;
    private void Update()
    {
        // EXEMPLO — vibra quando aperta espaço
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Vibrar(lowFreq, highFreq, duration); // vibração média por 0.5s
        }
    }

    public void Vibrar(float lowFreq, float highFreq, float duration)
    {
        var gamepad = Gamepad.current;
        if (gamepad == null) return; // sem controle conectado
            
        gamepad.SetMotorSpeeds(lowFreq, highFreq);
        CancelInvoke(nameof(PararVibracao));
        Invoke(nameof(PararVibracao), duration);
    }

    private void PararVibracao()
    {
        var gamepad = Gamepad.current;
        if (gamepad == null) return;

        gamepad.SetMotorSpeeds(0, 0);
    }
}
