using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

public class LobbyManager : NetworkBehaviour
{
    public static LobbyManager Singleton { get; private set; }

    private const int MAX_JOGADORES = 4;
    private const int JOGADORES_MINIMOS = 2;

    [Header("Prefabs dos personagens")]
    [SerializeField] private GameObject[] prefabsDoBem = new GameObject[5];
    [SerializeField] private GameObject[] prefabsDoMal = new GameObject[5];

    [Header("Sprites dos personagens")]
    [SerializeField] public Sprite[] spritesPersonagens;
    [SerializeField] private Sprite[] spritesDoBem;
    [SerializeField] private Sprite[] spritesDoMal;

    [Header("Seleção de Mapas")]
    [SerializeField] private string[] cenasDisponiveis =
    {
        "Cadeia_Dentro",
        "Reformatorio"
    };
    private int indiceMapaSelecionado = 0;
    private string cenaSelecionada;
    public string CenaMapaSelecionada => cenaSelecionada;
    private HashSet<ulong> jogadoresProntosLoad = new HashSet<ulong>();
    private bool mapaJaFoiCarregado = false;
    private bool telaLoadSincronizada = false;

    [Header("Configuração das rodadas")]
    [SerializeField, Min(1)] private int duracaoRodadaNormal = 90;
    [SerializeField, Min(1)] private int duracaoRodadaFinal = 60;
    [SerializeField, Min(0)] private float intervaloEntreRodadas = 3f;

    private VisualElement[] imagensPegadores = new VisualElement[2];
    private VisualElement[] imagensVitimas = new VisualElement[2];

    public int RodadaAtual => rodadaAtual;

    public struct DadosJogador : INetworkSerializable, System.IEquatable<DadosJogador>
    {
        public ulong ClientId;
        public int PersonagemIndex;
        public bool IsReady;
        public bool IsOccupied;
        public bool IsPegador;
        public bool IsAI;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref PersonagemIndex);
            serializer.SerializeValue(ref IsReady);
            serializer.SerializeValue(ref IsOccupied);
            serializer.SerializeValue(ref IsPegador);
            serializer.SerializeValue(ref IsAI);
        }

        public bool Equals(DadosJogador other)
        {
            return ClientId == other.ClientId &&
                   PersonagemIndex == other.PersonagemIndex &&
                   IsReady == other.IsReady &&
                   IsOccupied == other.IsOccupied &&
                   IsPegador == other.IsPegador &&
                   IsAI == other.IsAI;
        }
    }

    public NetworkList<DadosJogador> slotsJogadores;

    private UIDocument uiDocument;
    private VisualElement root;
    private VisualElement painelLobby;
    private VisualElement[] cardSlots = new VisualElement[MAX_JOGADORES];
    private VisualElement[] imgPersonagens = new VisualElement[MAX_JOGADORES];
    private Label[] lblTipos = new Label[MAX_JOGADORES];
    private Button[] BotaoAnterior = new Button[MAX_JOGADORES];
    private Button[] BotaoProximo = new Button[MAX_JOGADORES];
    private Button[] BotaoPronto = new Button[MAX_JOGADORES];
    private Button BotaoIniciarPartida;
    private Label txtContagemRegressiva;

    private int rodadaAtual;
    private int pontosMal;
    private int pontosBem;
    private bool rodadaEmAndamento;
    private bool partidaFinalizada;
    private bool contagemRegressivaEmAndamento;
    private bool voltandoAoLobby;
    private bool voltandoAoMenu;
    private Coroutine rotinaContagem;
    private Coroutine rotinaCronometro;
    private Coroutine rotinaProximaRodada;

    private void Awake()
    {
        if (Singleton != null && Singleton != this)
        {
            Destroy(gameObject);
            return;
        }

        Singleton = this;
        slotsJogadores = new NetworkList<DadosJogador>();

        DontDestroyOnLoad(gameObject);
        
        if (cenasDisponiveis != null && cenasDisponiveis.Length > 0)
        {
            indiceMapaSelecionado = 0;
            cenaSelecionada = cenasDisponiveis[0];
        }
        else
        {
            Debug.LogError("Nenhum mapa foi encontrado");
        }
    }

    public override void OnNetworkSpawn()
    {
        uiDocument = GetComponent<UIDocument>();
        root = uiDocument != null ? uiDocument.rootVisualElement : null;
        MapearElementosUI();

        slotsJogadores.OnListChanged += OnSlotsMudaram;

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientStopped += AoClientParar;

        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConectou;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDesconectou;
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnSceneLoadEventCompleted;

            if (slotsJogadores.Count == 0)
            {
                for (int i = 0; i < MAX_JOGADORES; i++)
                    slotsJogadores.Add(new DadosJogador { IsOccupied = false });
            }

            AdicionarJogadorAoLobby(NetworkManager.Singleton.LocalClientId);
            PlayerMovement.JogadorCapturadoNoServidor += AoCapturarJogador;
        }

        AtualizarUI();
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientStopped -= AoClientParar;

            if (IsServer)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConectou;
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDesconectou;
                PlayerMovement.JogadorCapturadoNoServidor -= AoCapturarJogador;
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnSceneLoadEventCompleted;
            }
        }

        slotsJogadores.OnListChanged -= OnSlotsMudaram;

        if (Singleton == this)
            Singleton = null;
    }

    private void MapearElementosUI()
    {
        if (root == null)
            return;

        BotaoIniciarPartida = root.Q<Button>("iniciar");
        txtContagemRegressiva = root.Q<Label>("TxtContagemRegressiva");


        imagensPegadores[0] = root.Q<VisualElement>("Pegador_1");
        imagensPegadores[1] = root.Q<VisualElement>("Pegador_2");

        imagensVitimas[0] = root.Q<VisualElement>("Vitima_1");
        imagensVitimas[1] = root.Q<VisualElement>("Vitima_2");

        if (BotaoIniciarPartida != null)
        {
            BotaoIniciarPartida.clicked -= SolicitarInicioPartida;
            BotaoIniciarPartida.clicked += SolicitarInicioPartida;
        }

        for (int i = 0; i < MAX_JOGADORES; i++)
        {
            int index = i;
            VisualElement slot = root.Q<VisualElement>($"Slot_{index}");
            if (slot == null)
                continue;

            cardSlots[index] = slot;
            imgPersonagens[index] = slot.Q<VisualElement>("ImgPersonagem");
            lblTipos[index] = slot.Q<Label>("LblTipoJogador");
            BotaoAnterior[index] = slot.Q<Button>("BotaoAnterior");
            BotaoProximo[index] = slot.Q<Button>("BotaoProximo");
            BotaoPronto[index] = slot.Q<Button>("BotaoPronto");

            if (BotaoAnterior[index] != null)
            {
                BotaoAnterior[index].userData = index;
                BotaoAnterior[index].clicked += () => SolicitarTrocaPersonagem(-1);
            }

            if (BotaoProximo[index] != null)
            {
                BotaoProximo[index].userData = index;
                BotaoProximo[index].clicked += () => SolicitarTrocaPersonagem(1);
            }

            if (BotaoPronto[index] != null)
                BotaoPronto[index].clicked += SolicitarAlternarPronto;
        }
    }

    private void OnClientConectou(ulong clientId)
    {
        if (IsServer && !partidaFinalizada)
            AdicionarJogadorAoLobby(clientId);
    }

    private void OnClientDesconectou(ulong clientId)
    {
        if (!IsServer)
            return;

        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            if (slotsJogadores[i].IsOccupied && !slotsJogadores[i].IsAI && slotsJogadores[i].ClientId == clientId)
            {
                slotsJogadores[i] = new DadosJogador { IsOccupied = false };
                break;
            }
        }
        jogadoresProntosLoad.Remove(clientId);

        VerificarTodosProntosParaJogar();

        if (rodadaEmAndamento)
            VerificarVitimasRestantes();
    }

    private void AdicionarJogadorAoLobby(ulong clientId)
    {
        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            if (slotsJogadores[i].IsOccupied && slotsJogadores[i].ClientId == clientId)
                return;
        }

        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            if (!slotsJogadores[i].IsOccupied)
            {
                slotsJogadores[i] = new DadosJogador
                {
                    ClientId = clientId,
                    PersonagemIndex = 0,
                    IsReady = false,
                    IsOccupied = true,
                    IsPegador = false
                };
                return;
            }
        }
    }

    private void SolicitarTrocaPersonagem(int direcao)
    {
        if (NetworkManager.Singleton == null || partidaFinalizada)
            return;

        TrocarPersonagemServerRpc(direcao);
    }

    [Rpc(SendTo.Server)]
    private void TrocarPersonagemServerRpc(int direcao, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            if (!slotsJogadores[i].IsOccupied || slotsJogadores[i].ClientId != clientId)
                continue;

            DadosJogador dados = slotsJogadores[i];
            int quantidadeSprites = spritesPersonagens != null ? spritesPersonagens.Length : 0;
            if (quantidadeSprites == 0)
                return;

            dados.PersonagemIndex = (dados.PersonagemIndex + direcao + quantidadeSprites) % quantidadeSprites;
            dados.IsReady = false;
            slotsJogadores[i] = dados;
            return;
        }
    }

    private void SolicitarAlternarPronto()
    {
        if (NetworkManager.Singleton != null && !partidaFinalizada)
            AlternarProntoServerRpc();
    }

    [Rpc(SendTo.Server)]
    private void AlternarProntoServerRpc(RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            if (!slotsJogadores[i].IsOccupied || slotsJogadores[i].ClientId != clientId)
                continue;

            DadosJogador dados = slotsJogadores[i];
            dados.IsReady = !dados.IsReady;
            slotsJogadores[i] = dados;
            return;
        }
    }

    private void OnSlotsMudaram(NetworkListEvent<DadosJogador> changeEvent)
    {
        AtualizarUI();
    }

    private void AtualizarUI()
    {
        if (NetworkManager.Singleton == null)
            return;

        ulong meuId = NetworkManager.Singleton.LocalClientId;
        int jogadoresAtivos = 0;
        bool todosProntos = true;

        for (int i = 0; i < MAX_JOGADORES; i++)
        {
            if (cardSlots[i] == null)
                continue;

            if (i >= slotsJogadores.Count || !slotsJogadores[i].IsOccupied || slotsJogadores[i].IsAI)
            {
                cardSlots[i].style.display = DisplayStyle.None;
                continue;
            }

            DadosJogador dados = slotsJogadores[i];
            jogadoresAtivos++;
            cardSlots[i].style.display = DisplayStyle.Flex;

            if (lblTipos[i] != null)
                lblTipos[i].text = dados.ClientId == NetworkManager.ServerClientId ? "Host" : "Client";

            if (imgPersonagens[i] != null && spritesPersonagens != null &&
                dados.PersonagemIndex >= 0 && dados.PersonagemIndex < spritesPersonagens.Length)
            {
                imgPersonagens[i].style.backgroundImage =
                    new StyleBackground(spritesPersonagens[dados.PersonagemIndex]);
            }

            bool eMeuSlot = dados.ClientId == meuId;
            if (BotaoAnterior[i] != null) BotaoAnterior[i].style.display = eMeuSlot ? DisplayStyle.Flex : DisplayStyle.None;
            if (BotaoProximo[i] != null) BotaoProximo[i].style.display = eMeuSlot ? DisplayStyle.Flex : DisplayStyle.None;

            if (BotaoPronto[i] != null)
            {
                BotaoPronto[i].style.display = eMeuSlot ? DisplayStyle.Flex : DisplayStyle.None;
                BotaoPronto[i].text = dados.IsReady ? "Pronto!" : "Está pronto?";
            }

            if (!dados.IsReady)
                todosProntos = false;
        }

        if (BotaoIniciarPartida != null)
        {
            bool ehHost = NetworkManager.Singleton.IsHost;
            bool quantidadeValida = jogadoresAtivos >= 1 && jogadoresAtivos <= MAX_JOGADORES;
            BotaoIniciarPartida.style.display = ehHost ? DisplayStyle.Flex : DisplayStyle.None;
            BotaoIniciarPartida.SetEnabled(
                ehHost && quantidadeValida && todosProntos && !contagemRegressivaEmAndamento);
        }
    }

    private void SolicitarInicioPartida()
    {
        if (!IsServer || contagemRegressivaEmAndamento || partidaFinalizada)
            return;

        int jogadoresAtivos = 0;
        bool todosProntos = true;

        foreach (DadosJogador jogador in slotsJogadores)
        {
            if (!jogador.IsOccupied || jogador.IsAI)
                continue;

            jogadoresAtivos++;
            if (!jogador.IsReady)
                todosProntos = false;
        }

        if (jogadoresAtivos < 1 || jogadoresAtivos > MAX_JOGADORES)
        {
            return;
        }

        if (!todosProntos)
        {
            return;
        }

        contagemRegressivaEmAndamento = true;
        AtualizarUI();
        IniciarContagemRegressivaClientRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void IniciarContagemRegressivaClientRpc()
    {
        if (rotinaContagem != null)
            StopCoroutine(rotinaContagem);

        rotinaContagem = StartCoroutine(RoutineContagemRegressiva());
    }

    private IEnumerator RoutineContagemRegressiva()
    {
        for (int tempo = 3; tempo > 0; tempo--)
        {
            if (txtContagemRegressiva != null)
                txtContagemRegressiva.text = $"A partida começará em: {tempo}...";

            yield return new WaitForSeconds(1f);
        }

        if (txtContagemRegressiva != null)
            txtContagemRegressiva.text = string.Empty;

        EsconderUILobbyLocalmente();

        if (IsServer)
            IniciarPartida();
    }

    private void EsconderUILobbyLocalmente()
    {
        if (painelLobby == null && root != null)
        {
            painelLobby = root.Q<VisualElement>("TelaCustomConfig");
            if (painelLobby == null)
                painelLobby = root.Q<VisualElement>("Painel_Lobby");
        }

        if (painelLobby != null)
            painelLobby.style.display = DisplayStyle.None;
    }

    private void IniciarPartida()
    {
        if (!IsServer)
            return;

        PreencherSlotsComIAs();

        List<int> indicesAtivos = ObterSlotsAtivos();
        if (indicesAtivos.Count == 0)
            return;

        SortearEquipes(indicesAtivos);

        rodadaAtual = 1;
        pontosMal = 0;
        pontosBem = 0;
        partidaFinalizada = false;
        
        jogadoresProntosLoad.Clear();

        telaLoadSincronizada = false;
        mapaJaFoiCarregado = false;

        NetworkManager.Singleton.SceneManager.LoadScene("LoadScene", UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    private void PreencherSlotsComIAs()
    {
        if (!IsServer || NetworkManager.Singleton == null)
            return;

        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            if (slotsJogadores[i].IsOccupied)
                continue;

            slotsJogadores[i] = new DadosJogador
            {
                ClientId = NetworkManager.ServerClientId,
                PersonagemIndex = ObterIndicePersonagemAleatorioValido(),
                IsReady = true,
                IsOccupied = true,
                IsPegador = false,
                IsAI = true
            };
        }
    }

    private int ObterIndicePersonagemAleatorioValido()
    {
        int max = Mathf.Min(
            prefabsDoBem != null ? prefabsDoBem.Length : 0,
            prefabsDoMal != null ? prefabsDoMal.Length : 0);

        if (max <= 0)
            return 0;

        List<int> validos = new List<int>();
        for (int i = 0; i < max; i++)
        {
            if (prefabsDoBem[i] != null && prefabsDoMal[i] != null)
                validos.Add(i);
        }

        if (validos.Count == 0)
            return 0;

        return validos[Random.Range(0, validos.Count)];
    }

    private List<int> ObterSlotsAtivos()
    {
        List<int> indices = new List<int>();

        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            if (!slotsJogadores[i].IsOccupied)
                continue;

            if (slotsJogadores[i].IsAI ||
                NetworkManager.Singleton.ConnectedClients.ContainsKey(slotsJogadores[i].ClientId))
            {
                indices.Add(i);
            }
        }

        return indices;
    }

    private void SortearEquipes(List<int> indicesAtivos)
    {
        for (int i = indicesAtivos.Count - 1; i > 0; i--)
        {
            int aleatorio = Random.Range(0, i + 1);
            int temp = indicesAtivos[i];
            indicesAtivos[i] = indicesAtivos[aleatorio];
            indicesAtivos[aleatorio] = temp;
        }

        // Sempre 2 pegadores e 2 vítimas quando o lobby está completo (4 participantes)
        int quantidadeMal = indicesAtivos.Count >= MAX_JOGADORES
            ? 2
            : Mathf.Max(1, indicesAtivos.Count / 2);

        for (int i = 0; i < indicesAtivos.Count; i++)
        {
            int slotIndex = indicesAtivos[i];
            DadosJogador dados = slotsJogadores[slotIndex];

            dados.IsPegador = (i < quantidadeMal);

            slotsJogadores[slotIndex] = dados;
        }
    }
    private void SpawnarJogadoresDaRodada()
    {
        if (!IsServer)
            return;

        if (NetworkManager.Singleton == null)
            return;

        List<int> slotsAtivos = ObterSlotsAtivos();
        if (slotsAtivos.Count == 0)
            return;

        int indicePegadorSpawn = 0;
        int indiceVitimaSpawn = 0;

        foreach (int slotIndex in slotsAtivos)
        {
            DadosJogador slot = slotsJogadores[slotIndex];

            GameObject[] prefabs = slot.IsPegador ? prefabsDoMal : prefabsDoBem;

            if (prefabs == null || prefabs.Length == 0)
            {
                continue;
            }

            if (slot.PersonagemIndex < 0 || slot.PersonagemIndex >= prefabs.Length)
            {
                Debug.LogError($"[SPAWN] PersonagemIndex {slot.PersonagemIndex} fora da lista de prefabs ({prefabs.Length}).");
                continue;
            }

            GameObject prefab = prefabs[slot.PersonagemIndex];

            if (prefab == null || !prefab.TryGetComponent<NetworkObject>(out _))
            {
                Debug.LogError($"[SPAWN] Prefab nulo ou sem NetworkObject no índice {slot.PersonagemIndex}.");
                continue;
            }

            if (!NetworkManager.Singleton.NetworkConfig.Prefabs.Contains(prefab))
                Debug.LogError($"[SPAWN] '{prefab.name}' NÃO está na Network Prefabs List!");

            Transform[] listaSpawns = null;
            if (SpawnManager.Instance != null)
            {
                listaSpawns = slot.IsPegador
                    ? SpawnManager.Instance.GetSpawnsPegadores()
                    : SpawnManager.Instance.GetSpawnsVitimas();
            }
            else
            {
                Debug.LogWarning("[SPAWN] SpawnManager.Instance é null: não há SpawnManager na cena.");
            }

            int indiceSpawn = slot.IsPegador ? indicePegadorSpawn++ : indiceVitimaSpawn++;

            Vector3 posicaoSpawn;
            Quaternion rotacaoSpawn;

            if (listaSpawns != null && indiceSpawn < listaSpawns.Length && listaSpawns[indiceSpawn] != null)
            {
                posicaoSpawn = listaSpawns[indiceSpawn].position;
                rotacaoSpawn = listaSpawns[indiceSpawn].rotation;
                Debug.Log($"[SPAWN] {(slot.IsPegador ? "Pegador" : "Vítima")} #{indiceSpawn} -> ponto '{listaSpawns[indiceSpawn].name}' {posicaoSpawn}");
            }
            else
            {
                float offsetEquipe = slot.IsPegador ? -5f : 5f;
                posicaoSpawn = new Vector3(slotIndex * 3f + offsetEquipe, 1f, 0f);
                rotacaoSpawn = Quaternion.identity;
                Debug.LogWarning($"[SPAWN] FALLBACK para {(slot.IsPegador ? "Pegador" : "Vítima")} #{indiceSpawn}. " +
                                 $"Lista: {(listaSpawns == null ? "null" : listaSpawns.Length.ToString())} pontos.");
            }

            GameObject instancia = Instantiate(prefab, posicaoSpawn, rotacaoSpawn);
            NetworkObject networkObject = instancia.GetComponent<NetworkObject>();

            try
            {
                PlayerMovement movimento = instancia.GetComponent<PlayerMovement>();

                if (slot.IsAI && instancia.GetComponent<IAJogador>() == null)
                    instancia.AddComponent<IAJogador>();

                networkObject.SpawnWithOwnership(slot.ClientId);

                if (movimento != null)
                {
                    movimento.isAI.Value = slot.IsAI;
                    movimento.isPegador.Value = slot.IsPegador;
                    movimento.foiCapturado.Value = false;
                }

                Debug.Log($"[SPAWN] {instancia.name} netId={networkObject.NetworkObjectId} owner={networkObject.OwnerClientId} isAI={slot.IsAI}");

                if (movimento != null)
                    movimento.DefinirPosicaoInicialRpc(posicaoSpawn, rotacaoSpawn);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SPAWN] Falhou no slot {slotIndex}: {e}");
                if (instancia != null)
                    Destroy(instancia);
            }
        }
    }

    private void IniciarCronometro()
    {
        if (!IsServer)
            return;

        if (rotinaCronometro != null)
            StopCoroutine(rotinaCronometro);

        rodadaEmAndamento = true;
        rotinaCronometro = StartCoroutine(RotinaCronometro());
    }

    private IEnumerator RotinaCronometro()
    {
        int duracao = rodadaAtual == 3 ? duracaoRodadaFinal : duracaoRodadaNormal;
        int segundosRestantes = duracao;

        AtualizarHUDServidor(segundosRestantes);

        while (segundosRestantes > 0 && rodadaEmAndamento)
        {
            yield return new WaitForSeconds(1f);

            if (!rodadaEmAndamento)
                yield break;

            segundosRestantes--;
            AtualizarHUDServidor(segundosRestantes);
        }

        if (rodadaEmAndamento)
            FinalizarRodada(false);
    }

    private void AoCapturarJogador(PlayerMovement jogador)
    {
        if (!IsServer || !rodadaEmAndamento || jogador == null || jogador.isPegador.Value)
            return;

        VerificarVitimasRestantes();
    }

    private void VerificarVitimasRestantes()
    {
        if (!IsServer || !rodadaEmAndamento || NetworkManager.Singleton == null)
            return;

        foreach (NetworkObject objeto in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            PlayerMovement movimento = objeto.GetComponent<PlayerMovement>();
            if (movimento != null && !movimento.isPegador.Value && !movimento.foiCapturado.Value)
                return;
        }

        FinalizarRodada(true);
    }

    private void FinalizarRodada(bool malVenceu)
    {
        if (!IsServer || !rodadaEmAndamento || partidaFinalizada)
            return;

        rodadaEmAndamento = false;

        if (rotinaCronometro != null)
        {
            StopCoroutine(rotinaCronometro);
            rotinaCronometro = null;
        }

        if (malVenceu)
            pontosMal++;
        else
            pontosBem++;

        AtualizarHUDServidor(0);

        if (pontosMal >= 2 || pontosBem >= 2 || rodadaAtual >= 3)
        {
            partidaFinalizada = true;

            bool malVenceuPartida = pontosMal > pontosBem;

            DesativarControlesDosJogadoresClientRpc();

            ExibirVitoriaClientRpc(
                malVenceuPartida ? "Pegadores" : "Vítimas",
                pontosMal,
                pontosBem
            );

            return;
        }

        if (rotinaProximaRodada != null)
            StopCoroutine(rotinaProximaRodada);

        rotinaProximaRodada = StartCoroutine(AvancarParaProximaRodada());
    }
    public void MostrarUILobbyLocalmente()
    {
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();
        if (root == null && uiDocument != null)
            root = uiDocument.rootVisualElement;

        if (painelLobby == null && root != null)
        {
            painelLobby = root.Q<VisualElement>("TelaCustomConfig");
            if (painelLobby == null)
                painelLobby = root.Q<VisualElement>("Painel_Lobby");
        }

        if (painelLobby != null)
            painelLobby.style.display = DisplayStyle.Flex;

        MapearElementosUI();
        AtualizarUI();
    }

    public void VoltarAoMenuDesconectando()
    {
        if (voltandoAoMenu)
            return;

        voltandoAoMenu = true;
        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        StartCoroutine(RotinaDesconectarEIrParaMenu());
    }

    private IEnumerator RotinaDesconectarEIrParaMenu()
    {
        if (rotinaCronometro != null) StopCoroutine(rotinaCronometro);
        if (rotinaProximaRodada != null) StopCoroutine(rotinaProximaRodada);
        if (rotinaContagem != null) StopCoroutine(rotinaContagem);

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        while (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            yield return null;

        yield return null;

        if (NetworkManager.Singleton != null)
            Destroy(NetworkManager.Singleton.gameObject);

        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        Destroy(gameObject);
    }

    private void AoClientParar(bool eraHost)
    {
        if (voltandoAoMenu || eraHost)
            return;

        VoltarAoMenuDesconectando();
    }
    private void AtualizarSpritesEquipesLocalmente()
    {
        VisualElement hudRoot = root;
        if (UIManager.Instance != null)
        {
            UIDocument uiDocManager = UIManager.Instance.GetComponent<UIDocument>();
            if (uiDocManager != null && uiDocManager.rootVisualElement != null)
                hudRoot = uiDocManager.rootVisualElement;
        }

        if (hudRoot != null)
        {
            imagensPegadores[0] = hudRoot.Q<VisualElement>("Pegador_1");
            imagensPegadores[1] = hudRoot.Q<VisualElement>("Pegador_2");
            imagensVitimas[0] = hudRoot.Q<VisualElement>("Vitima_1");
            imagensVitimas[1] = hudRoot.Q<VisualElement>("Vitima_2");
        }

        for (int i = 0; i < imagensPegadores.Length; i++)
            ConfigurarImagemEquipe(imagensPegadores[i], null);

        for (int i = 0; i < imagensVitimas.Length; i++)
            ConfigurarImagemEquipe(imagensVitimas[i], null);

        int indicePegador = 0;
        int indiceVitima = 0;

        foreach (DadosJogador jogador in slotsJogadores)
        {
            if (!jogador.IsOccupied)
                continue;

            Sprite sprite = ObterSpriteEquipe(jogador.PersonagemIndex, jogador.IsPegador);
            if (sprite == null)
                continue;

            if (jogador.IsPegador && indicePegador < imagensPegadores.Length)
            {
                ConfigurarImagemEquipe(imagensPegadores[indicePegador], sprite);
                indicePegador++;
            }
            else if (!jogador.IsPegador && indiceVitima < imagensVitimas.Length)
            {
                ConfigurarImagemEquipe(imagensVitimas[indiceVitima], sprite);
                indiceVitima++;
            }
        }
    }

    private Sprite ObterSpriteEquipe(int personagemIndex, bool isPegador)
    {
        Sprite[] listaPreferida = isPegador ? spritesDoMal : spritesDoBem;
        if (listaPreferida != null &&
            personagemIndex >= 0 &&
            personagemIndex < listaPreferida.Length &&
            listaPreferida[personagemIndex] != null)
        {
            return listaPreferida[personagemIndex];
        }

        if (spritesPersonagens != null &&
            personagemIndex >= 0 &&
            personagemIndex < spritesPersonagens.Length)
        {
            return spritesPersonagens[personagemIndex];
        }

        return null;
    }

    private void ConfigurarImagemEquipe(VisualElement elemento, Sprite sprite)
    {
        if (elemento == null)
            return;

        if (sprite == null)
        {
            if (elemento is Image imgVazia)
                imgVazia.sprite = null;

            elemento.style.backgroundImage = StyleKeyword.None;
            elemento.style.display = DisplayStyle.None;
            return;
        }

        if (elemento is Image img)
        {
            img.sprite = sprite;
            img.scaleMode = ScaleMode.ScaleToFit;
            elemento.style.backgroundImage = StyleKeyword.None;
        }
        else
        {
            elemento.style.backgroundImage = new StyleBackground(sprite);
        }

        elemento.style.display = DisplayStyle.Flex;
    }

    private IEnumerator AvancarParaProximaRodada()
    {
        yield return new WaitForSeconds(intervaloEntreRodadas);

        DespawnarJogadores();

        rodadaAtual++;

        yield return null;

        SpawnarJogadoresDaRodada();

        BloquearCursorClientRpc();

        IniciarCronometro();

        rotinaProximaRodada = null;
    }
    [Rpc(SendTo.ClientsAndHost)]
    private void DesativarControlesDosJogadoresClientRpc()
    {
        if (NetworkManager.Singleton == null)
            return;

        foreach (NetworkObject objeto in
                 NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            if (objeto == null)
                continue;

            PlayerMovement movimento =
                objeto.GetComponentInChildren<PlayerMovement>(true);

            if (movimento == null)
                continue;

            MonoBehaviour[] scripts =
                movimento.GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour script in scripts)
            {
                if (script == null)
                    continue;

                script.enabled = false;
            }

            MonoBehaviour[] scriptsFilhos =
                movimento.GetComponentsInChildren<MonoBehaviour>(true);

            foreach (MonoBehaviour script in scriptsFilhos)
            {
                if (script == null)
                    continue;

                script.enabled = false;
            }
        }

        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }
    private void DespawnarJogadores()
    {
        if (!IsServer || NetworkManager.Singleton == null)
            return;

        List<NetworkObject> jogadoresParaRemover = new List<NetworkObject>();

        foreach (NetworkObject objeto in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            if (objeto != null && objeto.GetComponent<PlayerMovement>() != null)
                jogadoresParaRemover.Add(objeto);
        }

        foreach (NetworkObject objeto in jogadoresParaRemover)
        {
            if (objeto != null && objeto.IsSpawned)
                objeto.Despawn(true);
        }
    }
    private void OnSceneLoadEventCompleted(string sceneName, UnityEngine.SceneManagement.LoadSceneMode loadSceneMode, List<ulong> clientsCompleted,List<ulong> clientsTimedOut)
    {
        if (!IsServer)
            return;

        
        if (sceneName == "LoadScene")
        {
            telaLoadSincronizada = true;

            VerificarTodosProntosParaJogar();
        }

    
        else if (sceneName == cenaSelecionada)
        {
            StartCoroutine(AtrasarExibicaoHUD());
        }
        else if (sceneName == "MainMenu" && voltandoAoLobby)
        {
            voltandoAoLobby = false;
            VoltarAoLobbyClientRpc();
        }
    }
    private IEnumerator CarregarMapaSelecionado()
    {
        
        yield return null;

        if (!IsServer || NetworkManager.Singleton == null)
            yield break;

        if (string.IsNullOrEmpty(cenaSelecionada))
        {
            Debug.LogError("Nenhum mapa foi selecionado!");
            mapaJaFoiCarregado = false;
            yield break;
        }

        Debug.Log($"Todos terminaram o carregamento. Indo para: {cenaSelecionada}");

        var status = NetworkManager.Singleton.SceneManager.LoadScene(
            cenaSelecionada,
            UnityEngine.SceneManagement.LoadSceneMode.Single
        );

        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError($"Falha ao carregar o mapa: {status}");
            mapaJaFoiCarregado = false;
        }
    }
    public void InformarCarregamentoLocalConcluido()
    {
        if (!IsSpawned || NetworkManager.Singleton == null)
            return;

        
        if (IsServer)
        {
            RegistrarJogadorPronto(NetworkManager.Singleton.LocalClientId);
        }
        else
        {
            
            InformarCarregamentoProntoServerRpc();
        }
    }

    [Rpc(SendTo.Server)]
    private void InformarCarregamentoProntoServerRpc(
        RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        RegistrarJogadorPronto(clientId);
    }

    private void RegistrarJogadorPronto(ulong clientId)
    {
        if (!IsServer || NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton.ConnectedClients.ContainsKey(clientId))
            return;

        jogadoresProntosLoad.Add(clientId);

        VerificarTodosProntosParaJogar();
    }

    private void VerificarTodosProntosParaJogar()
    {
        if (!IsServer ||
            !telaLoadSincronizada ||
            mapaJaFoiCarregado ||
            NetworkManager.Singleton == null)
            return;

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (!jogadoresProntosLoad.Contains(clientId))
                return;
        }

        mapaJaFoiCarregado = true;

        StartCoroutine(CarregarMapaSelecionado());
    }

    private IEnumerator AtrasarExibicaoHUD()
    {
        yield return null;

        ExibirHUDClientRpc();
        BloquearCursorClientRpc();
        SpawnarJogadoresDaRodada();
        IniciarCronometro();
    }
    private void AtualizarHUDServidor(int segundos)
    {
        AtualizarHUDClientRpc(segundos, rodadaAtual, pontosMal, pontosBem);
    }
    [Rpc(SendTo.ClientsAndHost)]
    private void AtualizarHUDClientRpc(int segundos, int rodada, int mal, int bem)
    {
        UIManager ui = FindFirstObjectByType<UIManager>();

        if (ui != null)
            ui.AtualizarHUD(segundos, rodada, mal, bem);

        AtualizarSpritesEquipesLocalmente();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ExibirHUDClientRpc()
    {
        UIManager ui = FindFirstObjectByType<UIManager>();
        if (ui != null)
        {
            ui.AtivarHUDPartida();

            if (NetworkManager.Singleton != null)
            {
                ulong meuId = NetworkManager.Singleton.LocalClientId;
                foreach (DadosJogador slot in slotsJogadores)
                {
                    if (!slot.IsOccupied || slot.IsAI || slot.ClientId != meuId)
                        continue;

                    Sprite spriteLocal = ObterSpriteEquipe(slot.PersonagemIndex, slot.IsPegador);
                    ui.MostrarBannerTime(slot.IsPegador, spriteLocal);
                    break;
                }
            }
        }

        AtualizarSpritesEquipesLocalmente();
    }
    [Rpc(SendTo.ClientsAndHost)]
    private void ExibirVitoriaClientRpc(string vencedor, int mal, int bem)
    {
        UIManager ui = FindFirstObjectByType<UIManager>();

        if (ui != null)
            ui.ExibirTelaVitoria(vencedor, mal, bem);
    }
    public void SolicitarVoltaAoLobby()
    {
        if (!IsSpawned || NetworkManager.Singleton == null)
            return;

        VoltarAoLobbyServerRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void VoltarAoLobbyServerRpc(RpcParams rpcParams = default)
    {
        if (!IsServer || !partidaFinalizada)
            return;

        DespawnarJogadores();

        if (rotinaCronometro != null)
            StopCoroutine(rotinaCronometro);

        if (rotinaProximaRodada != null)
            StopCoroutine(rotinaProximaRodada);

        if (rotinaContagem != null)
            StopCoroutine(rotinaContagem);

        rodadaAtual = 0;
        pontosMal = 0;
        pontosBem = 0;
        rodadaEmAndamento = false;
        partidaFinalizada = false;
        contagemRegressivaEmAndamento = false;
        telaLoadSincronizada = false;
        mapaJaFoiCarregado = false;
        jogadoresProntosLoad.Clear();

        for (int i = 0; i < slotsJogadores.Count; i++)
        {
            DadosJogador dados = slotsJogadores[i];

            if (!dados.IsOccupied)
                continue;

            if (dados.IsAI)
            {
                slotsJogadores[i] = new DadosJogador { IsOccupied = false };
                continue;
            }

            dados.IsReady = false;
            dados.IsPegador = false;
            slotsJogadores[i] = dados;
        }

        voltandoAoLobby = true;
        var status = NetworkManager.Singleton.SceneManager.LoadScene(
            "MainMenu",
            UnityEngine.SceneManagement.LoadSceneMode.Single
        );

        if (status != SceneEventProgressStatus.Started)
        {
            voltandoAoLobby = false;
            VoltarAoLobbyClientRpc();
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void VoltarAoLobbyClientRpc()
    {
        UIManager ui = FindFirstObjectByType<UIManager>();

        if (ui != null)
            ui.ExibirLobby();

        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void BloquearCursorClientRpc()
    {
        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;
    }

    public bool SelecionarMapa(int indice)
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsListening ||
            !IsServer ||
            !NetworkManager.Singleton.IsHost)
        {
            Debug.LogWarning("Somente o host pode selecionar mapas!");
            return false;
        }

        if (cenasDisponiveis == null ||
            indice < 0 ||
            indice >= cenasDisponiveis.Length)
        {
            Debug.LogWarning("Índice de mapa inválido!");
            return false;
        }

        string novaCena = cenasDisponiveis[indice];

        if (string.IsNullOrWhiteSpace(novaCena))
        {
            Debug.LogWarning("O nome da cena está vazio!");
            return false;
        }

        indiceMapaSelecionado = indice;
        cenaSelecionada = novaCena;

        Debug.Log($"Mapa selecionado pelo host: {cenaSelecionada}");

        return true;
    }
}
