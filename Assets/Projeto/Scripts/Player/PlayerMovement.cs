
using AudioSystem;
using System;
using System.Collections;
using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NetworkObject))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("Movimentação")]
    [SerializeField] private float velocidade = 5f;
    [SerializeField] private float gravidade = -20f;
    [SerializeField] private float velocidadeRotacao = 10f;
    [SerializeField] private float alturaPulo = 1.5f;
    [SerializeField] private float multiplicadorDoubleJump = 1.2f;

    [Header("Dash")]
    [SerializeField] private float velocidadeDash = 18f;
    [SerializeField] private float duracaoDash = 0.2f;

    [Header("Captura")]
    [SerializeField] private float distanciaInteracao = 3f;
    [SerializeField] private float distanciaCaptura = 2f;

    [Header("Câmera")]
    [SerializeField] private CinemachineCamera cameraDoPrefab;
    [SerializeField] private Transform cameraTarget;

    [Header("Sons")]
    [SerializeField] SoundData passo1;
    [SerializeField] SoundData passo2;
    [SerializeField] SoundData dash;
    [SerializeField] SoundData pulo;
    [SerializeField] SoundData powerup;



    public NetworkVariable<bool> isPegador = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> foiCapturado = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> isAI = new NetworkVariable<bool>(false);

    public NetworkVariable<bool> atordoado = new NetworkVariable<bool>(false);

    public float DistanciaCaptura => distanciaCaptura;
    public float Velocidade => velocidade;
    public float VelocidadeDash => velocidadeDash;
    public float DuracaoDash => duracaoDash;

    public static event Action<PlayerMovement> JogadorCapturadoNoServidor;


    private CharacterController controlador;
    private InputSystem_Actions controles;
    private Animator animator;
    private float velocidadeVertical;

    private PlayerPowerUps powerUps;

    private float fimAtordoamento;
    private float dashRestante;
    private Vector3 dashDirecao;

    private float tempoUltimoPulo;
    private int indiceLayerBraco = -1;
    private Coroutine rotinaLayerBraco;

    private void Awake()
    {
        controlador = GetComponent<CharacterController>();
        controles = new InputSystem_Actions();
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
            indiceLayerBraco = animator.GetLayerIndex("BracoInteract");
        powerUps = GetComponent<PlayerPowerUps>();

        if (GetComponent<EfeitosVisuaisJogador>() == null)
            gameObject.AddComponent<EfeitosVisuaisJogador>();
    }

    public override void OnNetworkSpawn()
    {
        isAI.OnValueChanged += AoMudarIsAI;

        if (!IsOwner || isAI.Value || GetComponent<IAJogador>() != null)
            return;

        controles.Enable();
        controles.Player.Jump.performed += Pular;
        controles.Player.Interact.performed += Interagir;
    }

    private void AoMudarIsAI(bool antigo, bool novo)
    {
        if (novo && controles != null)
        {
            controles.Player.Jump.performed -= Pular;
            controles.Player.Interact.performed -= Interagir;
            controles.Disable();
        }
    }

    public override void OnNetworkDespawn()
    {
        isAI.OnValueChanged -= AoMudarIsAI;

        if (IsOwner && !isAI.Value && GetComponent<IAJogador>() == null && controles != null)
        {
            controles.Player.Jump.performed -= Pular;
            controles.Player.Interact.performed -= Interagir;
            controles.Disable();
        }
    }


    private void Update()
    {
        if (IsServer && atordoado.Value && Time.time >= fimAtordoamento)
            atordoado.Value = false;

        if (!IsOwner || isAI.Value || foiCapturado.Value)
            return;

        Movimentar();
        AtualizarAnimacao();
    }

    private void Pular(InputAction.CallbackContext context)
    {
        if (foiCapturado.Value)
            return;

        if (controlador.isGrounded)
        {
            velocidadeVertical = Mathf.Sqrt(alturaPulo * -2f * gravidade);
            tempoUltimoPulo = Time.time;

            if (animator != null)
                animator.SetTrigger("Pular");
            return;
        }

        if (Time.time - tempoUltimoPulo < 0.2f)
            return;

        if (powerUps != null && powerUps.TentarUsar(PowerUpTipo.DoubleJump))
        {
            velocidadeVertical = Mathf.Sqrt(alturaPulo * multiplicadorDoubleJump * -2f * gravidade);

            if (animator != null)
                animator.SetTrigger("Pular");
        }
    }

    private void Interagir(InputAction.CallbackContext context)
    {
        if (!isPegador.Value || foiCapturado.Value || atordoado.Value)
            return;

        DispararAnimacaoInteragirLocal();
        TocarAnimacaoInteragirServerRpc();

        Transform camTransform = ObterTransformCamera();
        if (camTransform == null)
            return;

        Vector3 origem = transform.position + Vector3.up * 1.0f;
        Vector3 direcao = camTransform.forward;

        RaycastHit[] hits = Physics.SphereCastAll(
            origem,
            0.35f,
            direcao,
            distanciaInteracao,
            ~0,
            QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        PlayerMovement alvo = null;

        foreach (var hit in hits)
        {
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;

            PlayerMovement potentialTarget = hit.collider.GetComponentInParent<PlayerMovement>();

            if (potentialTarget != null)
            {
                if (potentialTarget == this || potentialTarget.isPegador.Value)
                    continue;

                alvo = potentialTarget;
                break;
            }
            else
            {
                break;
            }
        }

        if (alvo == null)
        {
            return;
        }

        if (alvo.foiCapturado.Value)
        {
            return;
        }

        float distancia = Vector3.Distance(transform.position, alvo.transform.position);
        if (distancia > distanciaCaptura)
        {
            return;
        }

        SolicitarCapturaServerRpc(alvo.NetworkObjectId);
    }

    [ServerRpc]
    private void SolicitarCapturaServerRpc(ulong idObjetoAlvo)
    {
        if (!isPegador.Value || foiCapturado.Value)
            return;

        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects
            .TryGetValue(idObjetoAlvo, out NetworkObject objetoAlvo))
        {
            return;
        }

        PlayerMovement alvo = objetoAlvo.GetComponent<PlayerMovement>();

        if (alvo == null ||
            alvo == this ||
            alvo.isPegador.Value ||
            alvo.foiCapturado.Value)
        {
            return;
        }

        float distancia = Vector3.Distance(
            transform.position,
            alvo.transform.position);

        if (distancia > distanciaCaptura)
            return;

        alvo.Morrer();
    }

    public void Morrer()
    {
        if (!IsServer || foiCapturado.Value)
            return;

        foiCapturado.Value = true;

        JogadorCapturadoNoServidor?.Invoke(this);

        MorrerClientRpc();
    }


    [Rpc(SendTo.ClientsAndHost)]
    private void MorrerClientRpc()
    {
        if (animator != null)
            animator.SetTrigger("Morrer");

        if (controlador != null)
            controlador.enabled = false;

        if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var navAgent))
            navAgent.enabled = false;

        if (IsServer)
            StartCoroutine(RemoverAposMorte());
    }

    private IEnumerator RemoverAposMorte()
    {
        yield return new WaitForSeconds(0.5f);

        if (IsServer && NetworkObject.IsSpawned)
            NetworkObject.Despawn();
    }
    [Rpc(SendTo.Owner)]
    public void DefinirPosicaoInicialRpc(Vector3 posicao, Quaternion rotacao)
    {
        if (controlador != null)
            controlador.enabled = false;

        transform.SetPositionAndRotation(posicao, rotacao);

        if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var navAgent) && navAgent.enabled)
            navAgent.Warp(posicao);

        if (controlador != null)
            controlador.enabled = true;

        velocidadeVertical = 0f;
    }

    public void ServidorCapturar(PlayerMovement alvo)
    {
        if (!IsServer || !isPegador.Value || foiCapturado.Value || atordoado.Value)
            return;

        if (alvo == null || alvo == this || alvo.isPegador.Value || alvo.foiCapturado.Value)
            return;

        if (Vector3.Distance(transform.position, alvo.transform.position) > distanciaCaptura)
            return;

        TocarAnimacaoInteragirClientRpc();
        alvo.Morrer();
    }

    [Rpc(SendTo.Server)]
    private void TocarAnimacaoInteragirServerRpc()
    {
        TocarAnimacaoInteragirClientRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void TocarAnimacaoInteragirClientRpc()
    {
        if (IsOwner && !isAI.Value)
            return;

        DispararAnimacaoInteragirLocal();
    }

    private void DispararAnimacaoInteragirLocal()
    {
        if (animator == null)
            return;

        if (indiceLayerBraco > 0)
        {
            if (rotinaLayerBraco != null)
                StopCoroutine(rotinaLayerBraco);
            rotinaLayerBraco = StartCoroutine(RotinaPesoLayerBraco());
        }

        animator.SetTrigger("Interact");
    }

    private IEnumerator RotinaPesoLayerBraco()
    {
        animator.SetLayerWeight(indiceLayerBraco, 1f);
        yield return new WaitForSeconds(0.55f);
        if (animator != null && indiceLayerBraco > 0)
            animator.SetLayerWeight(indiceLayerBraco, 0f);
        rotinaLayerBraco = null;
    }

    public void AtualizarAnimacaoVelocidade(float speed)
    {
        if (animator != null)
            animator.SetFloat("Speed", speed);
    }

    private Transform ObterTransformCamera()
    {
        if (Camera.main != null)
            return Camera.main.transform;

        if (cameraTarget != null)
            return cameraTarget;

        return transform;
    }

    private void Movimentar()
    {
        bool parado = atordoado.Value;
        if (parado)
            dashRestante = 0f;

        if (dashRestante > 0f)
        {
            dashRestante -= Time.deltaTime;

            Vector3 mov = dashDirecao * velocidadeDash;
            AplicarGravidade(ref mov);
            controlador.Move(mov * Time.deltaTime);
            return;
        }

        Vector2 entrada = parado ? Vector2.zero : controles.Player.Move.ReadValue<Vector2>();
        Transform cameraTransform = ObterTransformCamera();

        Vector3 frente = cameraTransform.forward;
        Vector3 direita = cameraTransform.right;

        frente.y = 0f;
        direita.y = 0f;

        frente.Normalize();
        direita.Normalize();

        Vector3 movimento = frente * entrada.y + direita * entrada.x;

        if (movimento.sqrMagnitude > 0.01f)
        {
            Quaternion rotacaoAlvo = Quaternion.LookRotation(movimento);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                rotacaoAlvo,
                velocidadeRotacao * Time.deltaTime);
        }

        movimento *= velocidade;
        AplicarGravidade(ref movimento);

        controlador.Move(movimento * Time.deltaTime);
    }

    private void AtualizarAnimacao()
    {
        if (animator == null)
            return;

        Vector3 velocidadeHorizontal = controlador.velocity;
        velocidadeHorizontal.y = 0f;

        animator.SetFloat("Speed", velocidadeHorizontal.magnitude);
    }

    private void AplicarGravidade(ref Vector3 movimento)
    {
        if (controlador.isGrounded && velocidadeVertical < 0f)
            velocidadeVertical = -2f;

        velocidadeVertical += gravidade * Time.deltaTime;
        movimento.y = velocidadeVertical;
    }

    public void ServidorAtordoar(float duracao)
    {
        if (!IsServer || foiCapturado.Value)
            return;

        fimAtordoamento = Time.time + duracao;
        atordoado.Value = true;
    }

    public void IniciarDash()
    {
        Vector2 entrada = controles.Player.Move.ReadValue<Vector2>();
        Transform cam = ObterTransformCamera();

        Vector3 frente = cam.forward; frente.y = 0f; frente.Normalize();
        Vector3 direita = cam.right; direita.y = 0f; direita.Normalize();

        Vector3 dir = frente * entrada.y + direita * entrada.x;
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.forward;

        dashDirecao = dir.normalized;
        dashRestante = duracaoDash;
        transform.rotation = Quaternion.LookRotation(dashDirecao);
    }
}
