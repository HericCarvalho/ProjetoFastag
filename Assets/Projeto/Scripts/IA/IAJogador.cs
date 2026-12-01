using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controla jogadores IA no servidor usando NavMeshAgent, percepção limitada por visão/audição
/// e uso equilibrado de PowerUps para Pegadores e Vítimas.
/// </summary>
public class IAJogador : MonoBehaviour
{
    [Header("Percepção (Justa, sem saber tudo)")]
    [SerializeField] private float alcanceVisao = 26f;
    [SerializeField, Range(30f, 180f)] private float anguloVisao = 155f;
    [SerializeField] private float alcanceAudicaoPegador = 3.5f;
    [SerializeField] private float alcanceAudicaoVitima = 16f;
    [SerializeField] private float tempoMemoriaAlvo = 2.5f;
    [SerializeField] private float tempoMemoriaAmeaca = 3.8f;
    [SerializeField] private float intervaloDecisao = 0.10f;

    [Header("Movimentação e Patrulha")]
    [SerializeField] private float raioPatrulha = 26f;
    [SerializeField, Range(0.5f, 1.3f)] private float multiplicadorVelocidadePegador = 0.82f;
    [SerializeField, Range(0.5f, 1.3f)] private float multiplicadorVelocidadeVitima = 1.10f;
    [SerializeField] private float alcanceBuscaPowerUp = 20f;

    [Header("Combate e PowerUps (Balanceamento)")]
    [SerializeField] private float tempoReacaoCaptura = 0.42f;
    [SerializeField] private float cooldownCaptura = 1.5f;
    [SerializeField] private float cooldownPowerUpPegador = 6.0f;
    [SerializeField] private float cooldownPowerUpVitima = 1.8f;
    [SerializeField] private float imprecisaoMiraGraus = 3.0f;

    private NavMeshAgent agent;
    private PlayerMovement movimento;
    private PlayerPowerUps powerUps;

    private float proximoPensamento;
    private float proximoPowerUp;
    private float proximaCaptura;
    private float tempoAlvoEmAlcance;

    private PlayerMovement alvoAtual;
    private Vector3 ultimaPosicaoConhecida;
    private float fimMemoriaAlvo;
    private Vector3 ultimaPosicaoAmeaca;
    private float fimMemoriaAmeaca;
    private float proximaAtualizacaoFuga;

    private float dashRestante;
    private Vector3 dashDirecao;

    private Vector3 ultimaPosicaoCheck;
    private float tempoPreso;

    private static readonly float[] AngulosFuga = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f };

    private void Awake()
    {
        movimento = GetComponent<PlayerMovement>();
        powerUps = GetComponent<PlayerPowerUps>();
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
            agent = gameObject.AddComponent<NavMeshAgent>();
    }

    private void Start()
    {
        bool ehServidor = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        bool ehIA = movimento != null && movimento.isAI.Value;

        if (!ehServidor || !ehIA)
        {
            if (agent != null)
                agent.enabled = false;
            enabled = false;
            return;
        }

        ConfigurarAgent();
        PosicionarNoNavMesh();

        // Pequeno atraso inicial aleatório para as IAs não pensarem todas no mesmo frame
        proximoPensamento = Time.time + Random.Range(0.05f, intervaloDecisao);
        ultimaPosicaoCheck = transform.position;
    }

    private void ConfigurarAgent()
    {
        agent.enabled = true;
        agent.speed = ObterVelocidadeBase();
        agent.angularSpeed = 720f;
        agent.acceleration = 45f;
        agent.stoppingDistance = 0.25f;
        agent.autoBraking = false;

        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null)
        {
            float baseDosPesLocalY = cc.center.y - (cc.height * 0.5f);
            agent.baseOffset = -baseDosPesLocalY;
            agent.radius = cc.radius;
            agent.height = cc.height;
        }
        else
        {
            agent.radius = 0.45f;
            agent.height = 1.8f;
        }
    }

    private float ObterVelocidadeBase()
    {
        float vel = movimento != null ? movimento.Velocidade : 10f;
        return movimento != null && movimento.isPegador.Value
            ? vel * multiplicadorVelocidadePegador
            : vel * multiplicadorVelocidadeVitima;
    }

    private void PosicionarNoNavMesh()
    {
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 8f, NavMesh.AllAreas))
            agent.Warp(hit.position);
    }

    private void GarantirNoNavMesh()
    {
        if (agent.isOnNavMesh)
            return;

        PosicionarNoNavMesh();
    }

    private void OnDisable()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.ResetPath();
    }

    private void Update()
    {
        if (movimento == null || movimento.foiCapturado.Value)
        {
            if (agent != null && agent.enabled)
                agent.enabled = false;
            return;
        }

        if (!agent.enabled || !agent.isOnNavMesh)
        {
            GarantirNoNavMesh();
            if (!agent.isOnNavMesh)
                return;
        }

        if (movimento.atordoado.Value)
        {
            agent.isStopped = true;
            dashRestante = 0f;
            movimento.AtualizarAnimacaoVelocidade(0f);
            return;
        }

        agent.isStopped = false;

        if (dashRestante > 0f)
        {
            ExecutarDash();
            return;
        }

        if (Time.time >= proximoPensamento)
        {
            proximoPensamento = Time.time + intervaloDecisao;
            if (movimento.isPegador.Value)
                AtualizarComportamentoPegador();
            else
                AtualizarComportamentoVitima();

            VerificarSePreso();
        }

        if (movimento.isPegador.Value)
            TentarCapturarSeEmAlcance();

        movimento.AtualizarAnimacaoVelocidade(agent.velocity.magnitude);
    }

    private void ExecutarDash()
    {
        dashRestante -= Time.deltaTime;
        agent.Move(dashDirecao * movimento.VelocidadeDash * Time.deltaTime);
        if (dashDirecao.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(dashDirecao);
        movimento.AtualizarAnimacaoVelocidade(movimento.VelocidadeDash);
    }

    private void AtualizarComportamentoPegador()
    {
        PlayerMovement vitimaVisivel = EncontrarJogadorVisivel(procurarPegador: false);

        if (vitimaVisivel != null)
        {
            alvoAtual = vitimaVisivel;
            ultimaPosicaoConhecida = vitimaVisivel.transform.position;
            fimMemoriaAlvo = Time.time + tempoMemoriaAlvo;

            agent.speed = ObterVelocidadeBase();
            agent.SetDestination(vitimaVisivel.transform.position);

            TentarUsarPowerUpPegador(vitimaVisivel);
            return;
        }

        alvoAtual = null;

        // Se perdeu a vítima de vista recentemente, investiga a última posição conhecida
        if (Time.time < fimMemoriaAlvo)
        {
            if (Vector3.Distance(transform.position, ultimaPosicaoConhecida) > 1.2f)
            {
                agent.SetDestination(ultimaPosicaoConhecida);
                return;
            }
            fimMemoriaAlvo = 0f;
        }

        // Sem alvo à vista: busca PowerUp próximo ou patrulha o mapa
        if (TentarIrParaPowerUpProximo())
            return;

        PatrulharSeNecessario();
    }

    private void TentarCapturarSeEmAlcance()
    {
        if (alvoAtual == null || alvoAtual.foiCapturado.Value || Time.time < proximaCaptura)
        {
            tempoAlvoEmAlcance = 0f;
            return;
        }

        float dist = Vector3.Distance(transform.position, alvoAtual.transform.position);
        if (dist <= movimento.DistanciaCaptura && TemLinhaDeVisao(alvoAtual.transform))
        {
            tempoAlvoEmAlcance += Time.deltaTime;
            if (tempoAlvoEmAlcance >= tempoReacaoCaptura)
            {
                tempoAlvoEmAlcance = 0f;
                proximaCaptura = Time.time + cooldownCaptura;
                movimento.ServidorCapturar(alvoAtual);
            }
        }
        else
        {
            tempoAlvoEmAlcance = 0f;
        }
    }

    private void TentarUsarPowerUpPegador(PlayerMovement vitima)
    {
        if (powerUps == null || Time.time < proximoPowerUp)
            return;

        float dist = Vector3.Distance(transform.position, vitima.transform.position);
        Vector3 dir = vitima.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            return;

        // Usa Stun a média distância se tiver linha de visão
        if (dist >= 3.5f && dist <= 12f && powerUps.ServidorTemPowerUp(PowerUpTipo.Stun))
        {
            Vector3 dirComImprecisao = AplicarImprecisao(dir.normalized);
            Vector3 origem = transform.position + Vector3.up * 1.2f + dirComImprecisao * 0.8f;
            if (powerUps.ServidorLancarStun(origem, dirComImprecisao))
            {
                proximoPowerUp = Time.time + cooldownPowerUpPegador;
                return;
            }
        }

        // Usa Dash para encurtar distância quando a vítima está à vista entre 4m e 11m
        if (dist >= 4f && dist <= 11f && powerUps.ServidorTemPowerUp(PowerUpTipo.Dash))
        {
            if (powerUps.ServidorConsumirPowerUp(PowerUpTipo.Dash))
            {
                IniciarDashIA(dir.normalized);
                proximoPowerUp = Time.time + cooldownPowerUpPegador;
            }
        }
    }

    private void AtualizarComportamentoVitima()
    {
        List<PlayerMovement> pegadoresVisiveis = EncontrarJogadoresVisiveis(procurarPegador: true);

        if (pegadoresVisiveis.Count > 0)
        {
            agent.speed = ObterVelocidadeBase();

            PlayerMovement pegadorMaisPerto = pegadoresVisiveis[0];
            ultimaPosicaoAmeaca = pegadorMaisPerto.transform.position;
            fimMemoriaAmeaca = Time.time + tempoMemoriaAmeaca;

            Vector3 direcaoFuga = CalcularDirecaoFugaCombinada(pegadoresVisiveis);

            if (TentarUsarPowerUpVitima(pegadorMaisPerto, direcaoFuga))
                return;

            float distMaisPerto = Vector3.Distance(transform.position, pegadorMaisPerto.transform.position);
            if (Time.time >= proximaAtualizacaoFuga || distMaisPerto < 7f || !agent.hasPath || agent.remainingDistance < 3f)
            {
                Vector3 destinoFuga = EncontrarDestinoFugaValido(direcaoFuga, pegadoresVisiveis);
                agent.SetDestination(destinoFuga);
                proximaAtualizacaoFuga = Time.time + 0.45f;
            }
            return;
        }

        // Continua fugindo por alguns instantes após perder o pegador de vista
        if (Time.time < fimMemoriaAmeaca)
        {
            agent.speed = ObterVelocidadeBase();
            Vector3 dirFugaMemoria = transform.position - ultimaPosicaoAmeaca;
            dirFugaMemoria.y = 0f;
            if (dirFugaMemoria.sqrMagnitude > 0.01f)
            {
                if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 1.5f))
                    agent.SetDestination(EncontrarDestinoFugaValido(dirFugaMemoria.normalized, null));
                return;
            }
        }

        // Sem pegador à vista: coleta PowerUp próximo ou vaga pelo mapa
        if (TentarIrParaPowerUpProximo())
            return;

        PatrulharSeNecessario();
    }

    private Vector3 CalcularDirecaoFugaCombinada(List<PlayerMovement> pegadores)
    {
        Vector3 soma = Vector3.zero;
        foreach (PlayerMovement p in pegadores)
        {
            Vector3 afastamento = transform.position - p.transform.position;
            afastamento.y = 0f;
            float dist = Mathf.Max(1f, afastamento.magnitude);
            soma += afastamento.normalized / dist;
        }

        if (soma.sqrMagnitude < 0.001f)
            return transform.forward;

        return soma.normalized;
    }

    private bool TentarUsarPowerUpVitima(PlayerMovement pegador, Vector3 direcaoFuga)
    {
        if (powerUps == null || Time.time < proximoPowerUp)
            return false;

        float dist = Vector3.Distance(transform.position, pegador.transform.position);

        // Se o pegador entrou na zona de perigo, usa Dash na melhor direção livre
        if (dist <= 10.5f && powerUps.ServidorTemPowerUp(PowerUpTipo.Dash))
        {
            if (powerUps.ServidorConsumirPowerUp(PowerUpTipo.Dash))
            {
                Vector3 destino = EncontrarDestinoFugaValido(direcaoFuga, null);
                Vector3 dirDash = (destino - transform.position);
                dirDash.y = 0f;
                IniciarDashIA(dirDash.sqrMagnitude > 0.1f ? dirDash.normalized : direcaoFuga);
                proximoPowerUp = Time.time + cooldownPowerUpVitima;
                return true;
            }
        }

        // Se o pegador está perseguindo com linha de visão, atira Stun para ganhar tempo
        if (dist >= 3.0f && dist <= 13.5f && powerUps.ServidorTemPowerUp(PowerUpTipo.Stun))
        {
            Vector3 dirParaPegador = pegador.transform.position - transform.position;
            dirParaPegador.y = 0f;
            if (dirParaPegador.sqrMagnitude > 0.01f)
            {
                Vector3 dirMira = AplicarImprecisao(dirParaPegador.normalized);
                Vector3 origem = transform.position + Vector3.up * 1.2f + dirMira * 0.8f;
                if (powerUps.ServidorLancarStun(origem, dirMira))
                {
                    proximoPowerUp = Time.time + cooldownPowerUpVitima;
                    return false;
                }
            }
        }

        return false;
    }

    private void IniciarDashIA(Vector3 direcao)
    {
        dashDirecao = direcao.sqrMagnitude > 0.01f ? direcao.normalized : transform.forward;
        dashRestante = movimento.DuracaoDash;
    }

    private Vector3 AplicarImprecisao(Vector3 dir)
    {
        float angulo = Random.Range(-imprecisaoMiraGraus, imprecisaoMiraGraus);
        return (Quaternion.Euler(0f, angulo, 0f) * dir).normalized;
    }

    private static readonly float[] DistanciasFuga = { 10f, 18f };

    private Vector3 EncontrarDestinoFugaValido(Vector3 direcaoBase, List<PlayerMovement> pegadores)
    {
        Vector3 melhorPonto = Vector3.zero;
        float melhorPontuacao = float.MinValue;
        NavMeshPath caminho = new NavMeshPath();

        foreach (float distTeste in DistanciasFuga)
        {
            foreach (float angulo in AngulosFuga)
            {
                Vector3 dirTestada = Quaternion.Euler(0f, angulo, 0f) * direcaoBase;
                Vector3 candidato = transform.position + dirTestada * distTeste;

                if (!NavMesh.SamplePosition(candidato, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                    continue;

                if (!agent.CalculatePath(hit.position, caminho) || caminho.status != NavMeshPathStatus.PathComplete)
                    continue;

                float pontuacao = Vector3.Distance(transform.position, hit.position) * 0.5f;

                if (NavMesh.FindClosestEdge(hit.position, out NavMeshHit edgeHit, NavMesh.AllAreas))
                    pontuacao += Mathf.Min(edgeHit.distance, 3f) * 2.5f;

                if (pegadores != null && pegadores.Count > 0)
                {
                    float menorDistPegador = float.MaxValue;
                    foreach (PlayerMovement p in pegadores)
                    {
                        float d = Vector3.Distance(hit.position, p.transform.position);
                        if (d < menorDistPegador)
                            menorDistPegador = d;

                        float distAtualAoPegador = Vector3.Distance(transform.position, p.transform.position);
                        for (int c = 1; c < caminho.corners.Length; c++)
                        {
                            if (Vector3.Distance(caminho.corners[c], p.transform.position) < distAtualAoPegador * 0.85f)
                            {
                                pontuacao -= 25f;
                                break;
                            }
                        }
                    }
                    pontuacao += menorDistPegador * 2.5f;
                }

                if (pontuacao > melhorPontuacao)
                {
                    melhorPontuacao = pontuacao;
                    melhorPonto = hit.position;
                }
            }
        }

        if (melhorPontuacao > float.MinValue)
            return melhorPonto;

        return ObterPontoAleatorioNavMesh(raioPatrulha);
    }

    private bool TentarIrParaPowerUpProximo()
    {
        if (powerUps == null || !powerUps.ServidorTemSlotLivre())
            return false;

        PowerUpPickup[] pickups = FindObjectsByType<PowerUpPickup>(FindObjectsSortMode.None);
        PowerUpPickup melhor = null;
        float menorDist = alcanceBuscaPowerUp;

        foreach (PowerUpPickup pickup in pickups)
        {
            if (pickup == null || !pickup.isActiveAndEnabled)
                continue;

            Collider col = pickup.GetComponent<Collider>();
            if (col == null || !col.enabled)
                continue;

            float d = Vector3.Distance(transform.position, pickup.transform.position);
            if (d < menorDist && TemLinhaDeVisao(pickup.transform))
            {
                menorDist = d;
                melhor = pickup;
            }
        }

        if (melhor != null)
        {
            agent.SetDestination(melhor.transform.position);
            return true;
        }

        return false;
    }

    private void PatrulharSeNecessario()
    {
        if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 1.2f))
            agent.SetDestination(ObterPontoAleatorioNavMesh(raioPatrulha));
    }

    private Vector3 ObterPontoAleatorioNavMesh(float raio)
    {
        NavMeshPath caminho = new NavMeshPath();
        for (int tentativa = 0; tentativa < 10; tentativa++)
        {
            Vector3 aleatorio = transform.position + Random.insideUnitSphere * raio;
            aleatorio.y = transform.position.y;
            if (NavMesh.SamplePosition(aleatorio, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                if (agent.CalculatePath(hit.position, caminho) && caminho.status == NavMeshPathStatus.PathComplete)
                    return hit.position;
            }
        }

        return transform.position;
    }

    private void VerificarSePreso()
    {
        if (agent.hasPath && agent.remainingDistance > 1.5f)
        {
            if (Vector3.Distance(transform.position, ultimaPosicaoCheck) < 0.15f)
            {
                tempoPreso += intervaloDecisao;
                if (tempoPreso >= 1.6f)
                {
                    tempoPreso = 0f;
                    agent.SetDestination(ObterPontoAleatorioNavMesh(raioPatrulha));
                }
            }
            else
            {
                tempoPreso = 0f;
            }
        }
        else
        {
            tempoPreso = 0f;
        }

        ultimaPosicaoCheck = transform.position;
    }

    private PlayerMovement EncontrarJogadorVisivel(bool procurarPegador)
    {
        List<PlayerMovement> lista = EncontrarJogadoresVisiveis(procurarPegador);
        return lista.Count > 0 ? lista[0] : null;
    }

    private List<PlayerMovement> EncontrarJogadoresVisiveis(bool procurarPegador)
    {
        List<PlayerMovement> visiveis = new List<PlayerMovement>();
        if (NetworkManager.Singleton == null)
            return visiveis;

        float alcanceAudicaoAtual = movimento.isPegador.Value ? alcanceAudicaoPegador : alcanceAudicaoVitima;

        foreach (NetworkObject obj in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            if (obj == null)
                continue;

            PlayerMovement outro = obj.GetComponent<PlayerMovement>();
            if (outro == null || outro == movimento || outro.foiCapturado.Value)
                continue;

            if (outro.isPegador.Value != procurarPegador)
                continue;

            float dist = Vector3.Distance(transform.position, outro.transform.position);
            if (dist > alcanceVisao)
                continue;

            bool pertoPorAudicao = dist <= alcanceAudicaoAtual;
            if (!pertoPorAudicao)
            {
                Vector3 dir = (outro.transform.position - transform.position).normalized;
                if (Vector3.Angle(transform.forward, dir) > anguloVisao * 0.5f)
                    continue;
            }

            if (!TemLinhaDeVisao(outro.transform))
                continue;

            visiveis.Add(outro);
        }

        visiveis.Sort((a, b) =>
            Vector3.Distance(transform.position, a.transform.position)
            .CompareTo(Vector3.Distance(transform.position, b.transform.position)));

        return visiveis;
    }

    private bool TemLinhaDeVisao(Transform alvo)
    {
        Vector3 origem = transform.position + Vector3.up * 1.3f;
        Vector3 destino = alvo.position + Vector3.up * 1.1f;

        if (Physics.Linecast(origem, destino, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == alvo || hit.transform.IsChildOf(alvo))
                return true;

            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                return true;

            return false;
        }

        return true;
    }
}
