using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private CinemachineCamera cinemachine;
    [SerializeField] private Transform cameraTarget;
    [SerializeField] private float sensitivity = 0.1f;

    private InputSystem_Actions controls;
    private PlayerMovement movimento;
    private float yaw;
    private float pitch;

    private void Awake()
    {
        controls = new InputSystem_Actions();
        movimento = GetComponent<PlayerMovement>();
    }

    public override void OnNetworkSpawn()
    {
        if (movimento != null)
            movimento.isAI.OnValueChanged += AoMudarIsAI;

        AplicarCamera();
    }

    public override void OnGainedOwnership() => AplicarCamera();
    public override void OnLostOwnership() => AplicarCamera();

    private void AoMudarIsAI(bool antigo, bool novo) => AplicarCamera();

    private void AplicarCamera()
    {
        bool ehIA = movimento != null && (movimento.isAI.Value || GetComponent<IAJogador>() != null);

        if (cinemachine == null || cameraTarget == null)
            return;

        if (IsOwner && !ehIA)
        {
            cinemachine.gameObject.SetActive(true);
            cinemachine.Follow = cameraTarget;
            cinemachine.LookAt = cameraTarget;
            cinemachine.Priority = 20;

            yaw = transform.eulerAngles.y;
            controls.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            cinemachine.Priority = 0;
            cinemachine.gameObject.SetActive(false);
            controls.Disable();
        }
    }

    private void Update()
    {
        if (!IsOwner || (movimento != null && (movimento.isAI.Value || GetComponent<IAJogador>() != null)) || cameraTarget == null)
            return;

        cameraTarget.position = transform.position + new Vector3(0f, 0f, 0f);

        Vector2 mouse = controls.Player.Look.ReadValue<Vector2>();
        yaw += mouse.x * sensitivity;
        pitch = Mathf.Clamp(pitch - mouse.y * sensitivity, -40f, 70f);
        cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    public override void OnNetworkDespawn()
    {
        if (movimento != null)
            movimento.isAI.OnValueChanged -= AoMudarIsAI;

        controls?.Disable();
        if (IsOwner && (movimento == null || (!movimento.isAI.Value && GetComponent<IAJogador>() == null)))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}