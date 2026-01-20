using UnityEngine;
using Cinemachine;

public class CameraHitTilt : MonoBehaviour
{
    public CinemachineVirtualCamera vcam;
    public float tiltAmount = 10f;        // quanto entorta
    public float tiltSpeed = 8f;          // velocidade pra ir e voltar

    private float currentTilt = 0f;
    private float targetTilt = 0f;

    void Update()
    {
        // trigger de teste
        if (Input.GetKeyDown(KeyCode.Space))
        {
            // alterna: vai pro tilt e volta automaticamente
            targetTilt = tiltAmount;
            CancelInvoke(nameof(ResetTilt));
            Invoke(nameof(ResetTilt), 0.1f);
        }

        // transição suave
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSpeed);
        vcam.m_Lens.Dutch = currentTilt;
    }

    void ResetTilt()
    {
        targetTilt = 0f;
    }
}
