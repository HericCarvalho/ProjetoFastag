using AudioSystem;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    private VisualElement telaInicial;
    private VisualElement telaMenu;
    private VisualElement telaSelect;
    private VisualElement telaOptions;
    private VisualElement telaCustom;
    private VisualElement telaLobby;
    private VisualElement telaParty;
    private VisualElement telaCustomL;
    private VisualElement telaPrincipal;
    private VisualElement telaMapa;
    private VisualElement telaConfig;
    private VisualElement telaHUDPartida;
    private VisualElement telaHUDVitoria;
    private VisualElement telaOpcoes;
    private VisualElement telaSom;
    private VisualElement telaGrafico;
    private VisualElement telaFullScreen;
    private VisualElement tela16x9;

    private VisualElement telaAtual;
    private VisualElement subtelaAtual;

    private VisualElement TextoInicio;
    private Label texto;

    private TextField inputIP;
    private TextField inputPorta;

    private VisualElement[] telas;

    private Button jogar;
    private Button options;
    private Button sair;
    private Button partida;
    private Button criar;
    private Button sair2;
    private Button inicio;
    private Button sair3;
    private Button sair4;
    private Button Lobby;
    private Button Create;
    private Button createLobby;
    private Button Entrar;
    private Button Iniciar;
    private Button Conf;
    private Button Mapa;
    private Button Close2;
    private Button Close3;
    private Button Close4;
    private Button Close5;
    private Button Voltar;
    private Button Config1;
    private Button Config2;
    private Button Config3;
    private Button Config4;
    private Button menuVitoria;
    private Button lobbyVitoria;
    private Button Selecionar;
    private Button Selecionar2;

    private int indiceMapaExibido = 0;
    private ushort portaLobbyAtual = 7777;
    private Label lblPortaLobby;
    private Label lblStatusConexao;
    private bool conectandoComoCliente;
    

    [SerializeField] private SoundData clickSound;
    [SerializeField] private SoundData exitSound;
    [SerializeField] private UnityEngine.Video.VideoClip videoAbertura;
    [SerializeField] private UnityEngine.Video.VideoClip videoVitoria;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // =========================================================
    // ON ENABLE
    // =========================================================

    private void OnEnable()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;


        // =====================================================
        // ELEMENTOS
        // =====================================================

        // Secundários
        TextoInicio = root.Q<VisualElement>("TituloJogo");
        TextoInicio.pickingMode = PickingMode.Ignore;

        texto = root.Q<Label>("continue");
        texto?.AddToClassList("text-pisca");

        if (texto != null)
        {
            Piscar();
        }


        // =====================================================
        // TELAS
        // =====================================================

        telaInicial = root.Q<VisualElement>("TelaInicial");
        telaMenu = root.Q<VisualElement>("TelaMenu");
        telaSelect = root.Q<VisualElement>("TelaSelect");
        telaOptions = root.Q<VisualElement>("TelaOPtions");
        telaOpcoes =root.Q<VisualElement>("Options");
        telaSom = root.Q<VisualElement>("Som_menu");
        telaGrafico = root.Q<VisualElement>("GRAFICOS_menu");
        tela16x9 = root.Q<VisualElement>("TELA_16X9");
        telaFullScreen = root.Q<VisualElement>("fullScreen_root");
       
        telaCustom = root.Q<VisualElement>("TelaCustom");
        telaLobby = root.Q<VisualElement>("enterLobby");
        telaParty = root.Q<VisualElement>("createParty");
        telaCustomL = root.Q<VisualElement>("TelaCustomConfig");
        telaPrincipal = root.Q<VisualElement>("tela_principal");
        telaMapa = root.Q<VisualElement>("tela_mapa");
        telaConfig = root.Q<VisualElement>("tela_config");
        telaHUDPartida = root.Q<VisualElement>("TelaHUD_Partida");
        telaHUDVitoria = root.Q<VisualElement>("TelaHUD_Vitoria");
        inputIP = root.Q<TextField>("IP");
        inputPorta = root.Q<TextField>("Port");

        telas = new VisualElement[]
        {
            telaInicial,
            telaMenu,
            telaSelect,
            telaOptions,
            telaCustom,
            telaCustomL,
            telaHUDPartida
        };

        telaLobby?.SetEnabled(true);
        telaParty?.SetEnabled(true);
        telaPrincipal?.SetEnabled(true);
        telaMapa?.SetEnabled(true);
        telaConfig?.SetEnabled(true);
        telaHUDPartida?.SetEnabled(true);
        telaHUDVitoria?.SetEnabled(true);

        if (telaLobby != null)
            telaLobby.style.display = DisplayStyle.None;

        if (telaParty != null)
            telaParty.style.display = DisplayStyle.None;

        if (telaPrincipal != null)
            telaPrincipal.style.display = DisplayStyle.None;

        if (telaConfig != null)
            telaConfig.style.display = DisplayStyle.None;

        if (telaMapa != null)
            telaMapa.style.display = DisplayStyle.None;

        if (telaHUDPartida != null)
            telaHUDPartida.style.display = DisplayStyle.None;

        if (telaHUDVitoria != null)
            telaHUDVitoria.style.display = DisplayStyle.None;

        telaAtual = telaInicial;

       ManterViewportAtivo();

        AberturaVideo abertura = GetComponent<AberturaVideo>();
        if (abertura == null)
            abertura = gameObject.AddComponent<AberturaVideo>();
        abertura.IniciarSeNecessario(root, videoAbertura);


        // =====================================================
        // BOTÕES
        // =====================================================

        jogar = root.Q<Button>("play");
        options = root.Q<Button>("OPTIONS");
        sair = root.Q<Button>("Quit");
        partida = root.Q<Button>("Partidinha");
        criar = root.Q<Button>("CriarSala");
        sair2 = root.Q<Button>("Sair");
        sair3 = root.Q<Button>("Close");
        inicio = root.Q<Button>("Iniciar");
        sair4 = root.Q<Button>("fechar");
        Lobby = root.Q<Button>("lobby");
        Create = root.Q<Button>("create");
        createLobby = root.Q<Button>("createLobby");
        Entrar = root.Q<Button>("enter");
        inputIP?.RegisterValueChangedCallback(AoAlterarDadosConexao);
        inputPorta?.RegisterValueChangedCallback(AoAlterarDadosConexao);
        ConfigurarStatusConexao(root);
        AtualizarEstadoBotaoEntrar();
        ConfigurarPainelInfoRedeLobby();
        Iniciar = root.Q<Button>("iniciar");
        Conf = root.Q<Button>("conf");
        Mapa = root.Q<Button>("mapas");
        Close2 = root.Q<Button>("close2");
        Close3 = root.Q<Button>("close3");
        Close4 = root.Q<Button>("close4");
        Close5 = root.Q<Button>("close5");
        Voltar = root.Q<Button>("voltar");
        Config1 = root.Q<Button>("config1");
        Config2 = root.Q<Button>("config2");
        Config3 = root.Q<Button>("config3");
        Config4 = root.Q<Button>("config4");
        menuVitoria = root.Q<Button>("BotaoMenuPrincipal");
        lobbyVitoria = root.Q<Button>("BotaoVoltarLobby");
        Selecionar = root.Q<Button>("selecionar");
        Selecionar2 = root.Q<Button>("selecionar2");


        if (Selecionar != null)
        {
            
            Selecionar.userData = 0;

            Selecionar.RegisterCallback<ClickEvent>(EscolherMapa);
        }
        if (Selecionar2 != null)
        {

            Selecionar2.userData = 1;

            Selecionar2.RegisterCallback<ClickEvent>(EscolherMapa);
        }

        // =====================================================
        // EVENTOS DOS BOTÕES
        // =====================================================

        //botões menu
        jogar?.RegisterCallback<ClickEvent>(AbrirCustom);
        options?.RegisterCallback<ClickEvent>(AbrirOptions);
        sair?.RegisterCallback<ClickEvent>(SairJogo);
        Config1?.RegisterCallback<ClickEvent>(AbrirSom);
        Config2?.RegisterCallback<ClickEvent>(AbrirGraficos);
        Config4?.RegisterCallback<ClickEvent>(AbrirMenu);


        //botões tela select
        partida?.RegisterCallback<ClickEvent>(IniciarPartidaRede);
        criar?.RegisterCallback<ClickEvent>(AbrirCustom);


        //botões tela custom 
        Lobby?.RegisterCallback<ClickEvent>(AbrirLobby);
        Create?.RegisterCallback<ClickEvent>(AbrirParty);
        createLobby?.RegisterCallback<ClickEvent>(CriarPartidaHost);
        Entrar?.RegisterCallback<ClickEvent>(ConectarComoCliente);

        inicio?.RegisterCallback<ClickEvent>(AbrirMenu);

        //botões telaCustomL
        Iniciar?.RegisterCallback<ClickEvent>(IniciarPartidaRede);
        Conf?.RegisterCallback<ClickEvent>(AbrirConfig);
        Mapa?.RegisterCallback<ClickEvent>(AbrirMapa);
        Voltar?.RegisterCallback<ClickEvent>(VoltarLobby);
        


        //botoões saida
        sair2?.RegisterCallback<ClickEvent>(VoltarTela);
        sair3?.RegisterCallback<ClickEvent>(VoltarTela);
        sair4?.RegisterCallback<ClickEvent>(VoltarTela);
        Close2.RegisterCallback<ClickEvent>(VoltarSubtela);
        Close3.RegisterCallback<ClickEvent>(VoltarSubtela);
        Close4.RegisterCallback<ClickEvent>(VoltarConfig);
        Close5.RegisterCallback<ClickEvent>(VoltarConfig);

        //botoes vitoria
        menuVitoria?.RegisterCallback<ClickEvent>(VoltarMenuPrincipal);
        lobbyVitoria?.RegisterCallback<ClickEvent>(VoltarParaLobby);


        // =====================================================
        // SOM DOS BOTÕES
        // =====================================================

        jogar?.RegisterCallback<ClickEvent>(TocarSomBotao);
        options?.RegisterCallback<ClickEvent>(TocarSomBotao);
        sair?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Config1?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Config2?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Config4?.RegisterCallback<ClickEvent>(TocarSomBotao);

        partida?.RegisterCallback<ClickEvent>(TocarSomBotao);
        criar?.RegisterCallback<ClickEvent>(TocarSomBotao);

        Lobby?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Create?.RegisterCallback<ClickEvent>(TocarSomBotao);
        createLobby?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Entrar?.RegisterCallback<ClickEvent>(TocarSomBotao);

        inicio?.RegisterCallback<ClickEvent>(TocarSomBotao);

        //botões telaCustomL
        Iniciar?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Conf?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Mapa?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Voltar?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Selecionar?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Selecionar2?.RegisterCallback<ClickEvent>(TocarSomBotao);

        sair2?.RegisterCallback<ClickEvent>(TocarSomBotao);
        sair3?.RegisterCallback<ClickEvent>(TocarSomBotao);
        sair4?.RegisterCallback<ClickEvent>(TocarSomBotao);
        Close2.RegisterCallback<ClickEvent>(TocarSomBotao);
        Close3.RegisterCallback<ClickEvent>(TocarSomBotao);
        Close4.RegisterCallback<ClickEvent>(TocarSomBotao);
        Close5.RegisterCallback<ClickEvent>(TocarSomBotao);


        //botões vitoria
        menuVitoria?.RegisterCallback<ClickEvent>(TocarSomBotao);
        lobbyVitoria?.RegisterCallback<ClickEvent>(TocarSomBotao);
    }


    // =========================================================
    // ON DISABLE
    // =========================================================

    private void OnDisable()
    {
        // =====================================================
        // REMOVER EVENTOS DOS BOTÕES
        // =====================================================


        //botoes 
        jogar?.UnregisterCallback<ClickEvent>(AbrirCustom);
        options?.UnregisterCallback<ClickEvent>(AbrirOptions);
        sair?.UnregisterCallback<ClickEvent>(SairJogo);
        Config1?.UnregisterCallback<ClickEvent>(AbrirSom);
        Config2?.UnregisterCallback<ClickEvent>(AbrirGraficos);
        Config4?.UnregisterCallback<ClickEvent>(AbrirMenu);

        partida?.UnregisterCallback<ClickEvent>(IniciarPartidaRede);
        criar?.UnregisterCallback<ClickEvent>(AbrirCustom);

        Lobby?.UnregisterCallback<ClickEvent>(AbrirLobby);
        Create?.UnregisterCallback<ClickEvent>(AbrirParty);
        createLobby?.UnregisterCallback<ClickEvent>(CriarPartidaHost);
        Entrar?.UnregisterCallback<ClickEvent>(ConectarComoCliente);
        inputIP?.UnregisterValueChangedCallback(AoAlterarDadosConexao);
        inputPorta?.UnregisterValueChangedCallback(AoAlterarDadosConexao);

        inicio?.UnregisterCallback<ClickEvent>(AbrirMenu);

        //botões telaCustomL
        Iniciar?.UnregisterCallback<ClickEvent>(IniciarPartidaRede);
        Conf?.UnregisterCallback<ClickEvent>(AbrirConfig);
        Mapa?.UnregisterCallback<ClickEvent>(AbrirMapa);
        Voltar?.UnregisterCallback<ClickEvent>(VoltarLobby);
        Selecionar?.UnregisterCallback<ClickEvent>(EscolherMapa);
        Selecionar2?.UnregisterCallback<ClickEvent>(EscolherMapa);

        sair2?.UnregisterCallback<ClickEvent>(VoltarTela);
        sair3?.UnregisterCallback<ClickEvent>(VoltarTela);
        sair4?.UnregisterCallback<ClickEvent>(VoltarTela);
        Close2.UnregisterCallback<ClickEvent>(VoltarSubtela);
        Close3.UnregisterCallback<ClickEvent>(VoltarSubtela);
        Close4.UnregisterCallback<ClickEvent>(VoltarConfig);
        Close5.UnregisterCallback<ClickEvent>(VoltarConfig);

        //botões vitoria
        menuVitoria?.UnregisterCallback<ClickEvent>(VoltarMenuPrincipal);
        lobbyVitoria?.UnregisterCallback<ClickEvent>(VoltarParaLobby);


        // =====================================================
        // REMOVER SOM DOS BOTÕES
        // =====================================================

        jogar?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        options?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        sair?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Config1?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Config2?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Config4?.UnregisterCallback<ClickEvent>(TocarSomBotao);

        partida?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        criar?.UnregisterCallback<ClickEvent>(TocarSomBotao);

        Lobby?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Create?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        createLobby?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Entrar?.UnregisterCallback<ClickEvent>(TocarSomBotao);

        inicio?.UnregisterCallback<ClickEvent>(TocarSomBotao);

        Iniciar?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Conf?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Mapa?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Voltar?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Selecionar?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Selecionar2?.UnregisterCallback<ClickEvent>(TocarSomBotao);

        sair2?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        sair3?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        sair4?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Close2.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Close3.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Close4.UnregisterCallback<ClickEvent>(TocarSomBotao);
        Close5.UnregisterCallback<ClickEvent>(TocarSomBotao);


        //botões vitoria
        menuVitoria?.UnregisterCallback<ClickEvent>(TocarSomBotao);
        lobbyVitoria?.UnregisterCallback<ClickEvent>(TocarSomBotao);
    }


    // =========================================================
    // TRANSIÇÃO ENTRE TELAS
    // =========================================================

    private void MostrarTela(VisualElement novaTela)
    {
        if (telaAtual == novaTela)
        {
            return;
        }

        VisualElement antigaTela = telaAtual;

        if (antigaTela != null)
        {
            antigaTela.AddToClassList("tela-saindo");

            antigaTela.schedule.Execute(() =>
            {
                antigaTela.style.display = DisplayStyle.None;
                antigaTela.RemoveFromClassList("tela-saindo");

                AbrirNovaTela(novaTela);

            }).StartingIn(500);
        }
        else
        {
            AbrirNovaTela(novaTela);
        }
    }


    private void AbrirNovaTela(VisualElement novaTela)
    {
        novaTela.style.display = DisplayStyle.Flex;

        novaTela.AddToClassList("tela-entrando");

        novaTela.schedule.Execute(() =>
        {
            novaTela.RemoveFromClassList("tela-entrando");

        }).StartingIn(20);

        telaAtual = novaTela;
    }


    // =========================================================
    // SUBTELAS
    // =========================================================

    private void MostrarSubTela(VisualElement novaSubTela)
    {
        if (subtelaAtual != null)
        {
            subtelaAtual.style.display = DisplayStyle.None;
        }

        novaSubTela.style.display = DisplayStyle.Flex;

        subtelaAtual = novaSubTela;
    }


    // =========================================================
    // PISCAR TEXTO
    // =========================================================

    private void Piscar()
    {
        texto.style.opacity = 0.5f;
        texto.style.scale = new Scale(new Vector2(1.0f, 1.0f));

        texto.schedule.Execute(() =>
        {
            texto.style.opacity = 1f;
            texto.style.scale = new Scale(new Vector2(1.05f, 1.05f));

            texto.schedule.Execute(() =>
            {
                Piscar();

            }).StartingIn(500);

        }).StartingIn(500);
    }


    // =========================================================
    // SOM
    // =========================================================

    private void TocarSomBotao(ClickEvent evt)
    {
        Button botao = evt.currentTarget as Button;

        if (botao == null)
            return;

        SoundData som = clickSound;

        if (botao.name == "Sair" ||
            botao.name == "Close" ||
            botao.name == "fechar" ||
            botao.name == "Quit")
        {
            som = exitSound;
        }

        TocarSom(som);
    }


    private void TocarSom(SoundData som)
    {
        if (som == null)
            return;

        SoundManager.Instance
            .CreateSoundBuilder()
            .Play(som);
    }


    // =========================================================
    // NAVEGAÇÃO
    // =========================================================

    private void AbrirInicio()
    {
        MostrarTela(telaInicial);
    }


    private void AbrirMenu(ClickEvent evt)
    {
        MostrarTela(telaMenu);
    }


   // private void AbrirJogo(ClickEvent evt)
   // {
   //     MostrarTela(telaSelect);
   // }


    private void AbrirCustom(ClickEvent evt)
    {
        MostrarTela(telaCustom);
        MostrarSubTela(telaLobby);
    }


    private void AbrirLobby(ClickEvent evt)
    {
        MostrarSubTela(telaLobby);
    }


    private void AbrirParty(ClickEvent evt)
    {
        MostrarSubTela(telaParty);
    }


    private void AbrirOptions(ClickEvent evt)
    {
        MostrarTela(telaOptions);
        MostrarSubTela(telaOpcoes);
    }


    private void AbrirCustomL(ClickEvent evt)
    {
        MostrarTela(telaCustomL);
        MostrarSubTela(telaPrincipal);
    }

    private void AbrirMapa(ClickEvent evt)
    {
        AtualizarPermissaoSelecaoMapa();
        MostrarSubTela(telaMapa);
    }

    private void AbrirConfig(ClickEvent evt)
    {
        MostrarSubTela(telaConfig);
    }

    private void AbrirSom(ClickEvent evt)
    {
        MostrarSubTela(telaSom);
    }

    private void AbrirGraficos(ClickEvent evt)
    {
        MostrarSubTela(telaGrafico);
    }


    private void InicioJogo(ClickEvent evt)
    {
        SceneManager.LoadScene("LoadScene");
    }


    private void VoltarTela(ClickEvent evt)
    {
        MostrarTela(telaMenu);
    }
    private void VoltarSubtela(ClickEvent evt)
    {
        MostrarSubTela(telaPrincipal);
    }

    private void VoltarConfig(ClickEvent evt)
    {
        
        MostrarSubTela(telaOpcoes);
    }

    private void VoltarLobby(ClickEvent evt)
    {
        MostrarTela(telaCustom);
        MostrarSubTela(telaParty);
    }


    private void SairJogo(ClickEvent evt)
    {
        Debug.Log("Saindo");

        Application.Quit();
    }

    private void ManterViewportAtivo()
    {
        
        if (telaFullScreen != null)
        {
            telaFullScreen.SetEnabled(true);
            telaFullScreen.style.display = DisplayStyle.Flex;
        }

        
        if (tela16x9 != null)
        {
            tela16x9.SetEnabled(true);
            tela16x9.style.display = DisplayStyle.Flex;
        }
    }

    private void EscolherMapa(ClickEvent evt)
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsHost)
            return;

        if (LobbyManager.Singleton == null)
            return;

        Button botao = evt.currentTarget as Button;

        if (botao == null)
            return;

        int indice = (int)botao.userData;

        bool sucesso = LobbyManager.Singleton.SelecionarMapa(indice);

        if (sucesso)
        {
            Debug.Log($"Mapa selecionado: índice {indice}");

            MostrarSubTela(telaPrincipal);
        }
    }

    public void DefinirMapaExibido(int indice)
    {
        indiceMapaExibido = indice;
    }

    private void AtualizarPermissaoSelecaoMapa()
    {
        bool ehHost =
            NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsHost;

        if (Selecionar != null)
        {
            Selecionar.style.display =
                ehHost ? DisplayStyle.Flex : DisplayStyle.None;

            Selecionar.SetEnabled(ehHost);
        }
        if (Selecionar2 != null)
        {
            Selecionar2.style.display =
                ehHost ? DisplayStyle.Flex : DisplayStyle.None;

            Selecionar2.SetEnabled(ehHost);
        }
    }
    //Adionado pelo Heric
    private void CriarPartidaHost(ClickEvent evt)
    {
        if (NetworkManager.Singleton != null)
        {
            portaLobbyAtual = (ushort)Random.Range(7777, 10000);

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport != null)
                transport.SetConnectionData("127.0.0.1", portaLobbyAtual, "0.0.0.0");

            AtualizarTextoPortaLobby();
            NetworkManager.Singleton.StartHost();
        }

        AbrirCustomL(evt);
    }

    private void ConfigurarPainelInfoRedeLobby()
    {
        if (telaConfig == null)
            return;

        VisualElement painelExistente = telaConfig.Q<VisualElement>("PainelInfoRedeLobby");
        if (painelExistente != null)
        {
            lblPortaLobby = painelExistente.Q<Label>("LblPortaLobby");
            AtualizarTextoPortaLobby();
            return;
        }

        VisualElement container = new VisualElement
        {
            name = "PainelInfoRedeLobby"
        };
        container.style.width = Length.Percent(82);
        container.style.marginTop = 40;
        container.style.paddingTop = 24;
        container.style.paddingBottom = 24;
        container.style.paddingLeft = 28;
        container.style.paddingRight = 28;
        container.style.backgroundColor = new Color(0f, 0f, 0f, 0.72f);
        container.style.borderTopLeftRadius = 14;
        container.style.borderTopRightRadius = 14;
        container.style.borderBottomLeftRadius = 14;
        container.style.borderBottomRightRadius = 14;
        container.style.alignItems = Align.Center;

        lblPortaLobby = new Label
        {
            name = "LblPortaLobby",
            text = $"Porta da Sala: {portaLobbyAtual}"
        };
        lblPortaLobby.style.fontSize = 34;
        lblPortaLobby.style.unityFontStyleAndWeight = FontStyle.Bold;
        lblPortaLobby.style.color = new Color(1f, 0.85f, 0.25f, 1f);
        lblPortaLobby.style.unityTextAlign = TextAnchor.MiddleCenter;
        lblPortaLobby.style.marginBottom = 18;

        Label lblExplicacao = new Label
        {
            name = "LblExplicacaoIP",
            text =
                "Como descobrir seu IP para entrar na sala:\n\n" +
                "• Mesma rede (Wi-Fi / LAN) ou Radmin / Hamachi:\n" +
                "  Abra o Prompt de Comando (cmd), digite 'ipconfig' e copie o 'Endereço IPv4'\n" +
                "  (ou copie o IP exibido no Radmin/Hamachi).\n\n" +
                "• Pela Internet (fora de casa):\n" +
                "  Pesquise 'meu ip' no navegador (IPv4 público) e libere a porta acima (UDP)\n" +
                "  nas configurações do roteador (Port Forwarding).\n\n" +
                "• Para entrar, o jogador deve informar esse IP e a Porta acima."
        };
        lblExplicacao.style.fontSize = 20;
        lblExplicacao.style.color = Color.white;
        lblExplicacao.style.unityTextAlign = TextAnchor.UpperLeft;
        lblExplicacao.style.whiteSpace = WhiteSpace.Normal;

        container.Add(lblPortaLobby);
        container.Add(lblExplicacao);
        telaConfig.Add(container);
    }

    private void AtualizarTextoPortaLobby()
    {
        if (lblPortaLobby != null)
            lblPortaLobby.text = $"Porta da Sala: {portaLobbyAtual}";
    }
    private void IniciarPartidaRede(ClickEvent evt)
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            NetworkManager.Singleton.SceneManager.LoadScene("LoadScene", LoadSceneMode.Single);
        }
        else
        {
            SceneManager.LoadScene("LoadScene");
        }
    }
    private VisualElement bannerTimeContainer;
    private Coroutine rotinaBannerTime;

    public void MostrarBannerTime(bool isPegador, Sprite spritePersonagem)
    {
        VisualElement root = GetComponent<UIDocument>()?.rootVisualElement;
        if (root == null)
            return;

        if (rotinaBannerTime != null)
            StopCoroutine(rotinaBannerTime);

        rotinaBannerTime = StartCoroutine(RotinaBannerTime(root, isPegador, spritePersonagem));
    }

    private System.Collections.IEnumerator RotinaBannerTime(VisualElement root, bool isPegador, Sprite spritePersonagem)
    {
        if (bannerTimeContainer != null)
            bannerTimeContainer.RemoveFromHierarchy();

        VectorImage molduraSvg = Resources.Load<VectorImage>("BannerTimes/Times_MolduraDePerfil_Montado");

        bannerTimeContainer = new VisualElement
        {
            name = "BannerTimePartida",
            pickingMode = PickingMode.Ignore
        };
        bannerTimeContainer.style.position = Position.Absolute;
        bannerTimeContainer.style.left = 0;
        bannerTimeContainer.style.right = 0;
        bannerTimeContainer.style.top = 0;
        bannerTimeContainer.style.bottom = 0;
        bannerTimeContainer.style.justifyContent = Justify.Center;
        bannerTimeContainer.style.alignItems = Align.Center;
        bannerTimeContainer.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);
        bannerTimeContainer.style.opacity = 0f;

        Label lblTitulo = new Label(isPegador ? "VOCÊ É PEGADOR!" : "VOCÊ É VÍTIMA!")
        {
            pickingMode = PickingMode.Ignore
        };
        lblTitulo.style.fontSize = 56;
        lblTitulo.style.unityFontStyleAndWeight = FontStyle.Bold;
        lblTitulo.style.color = isPegador ? new Color(1f, 0.25f, 0.25f) : new Color(0.25f, 0.95f, 0.55f);
        lblTitulo.style.unityTextAlign = TextAnchor.MiddleCenter;
        lblTitulo.style.marginBottom = 18;
        lblTitulo.style.textShadow = new TextShadow
        {
            offset = new Vector2(0f, 3f),
            blurRadius = 8f,
            color = new Color(0f, 0f, 0f, 0.85f)
        };

        VisualElement moldura = new VisualElement { pickingMode = PickingMode.Ignore };
        moldura.style.width = 340;
        moldura.style.height = 340;
        moldura.style.alignItems = Align.Center;
        moldura.style.justifyContent = Justify.Center;
        if (molduraSvg != null)
        {
            moldura.style.backgroundImage = new StyleBackground(molduraSvg);
            moldura.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
        }

        if (spritePersonagem != null)
        {
            Image imgAvatar = new Image
            {
                sprite = spritePersonagem,
                scaleMode = ScaleMode.ScaleToFit,
                pickingMode = PickingMode.Ignore
            };
            imgAvatar.style.width = Length.Percent(74);
            imgAvatar.style.height = Length.Percent(74);
            moldura.Add(imgAvatar);
        }

        Label lblSub = new Label(isPegador ? "Capture todas as vítimas antes do tempo acabar!" : "Fuja dos pegadores e sobreviva até o fim!")
        {
            pickingMode = PickingMode.Ignore
        };
        lblSub.style.fontSize = 24;
        lblSub.style.unityFontStyleAndWeight = FontStyle.Bold;
        lblSub.style.color = Color.white;
        lblSub.style.unityTextAlign = TextAnchor.MiddleCenter;
        lblSub.style.marginTop = 18;
        lblSub.style.textShadow = new TextShadow
        {
            offset = new Vector2(0f, 2f),
            blurRadius = 6f,
            color = new Color(0f, 0f, 0f, 0.85f)
        };

        bannerTimeContainer.Add(lblTitulo);
        bannerTimeContainer.Add(moldura);
        bannerTimeContainer.Add(lblSub);
        root.Add(bannerTimeContainer);
        bannerTimeContainer.BringToFront();

        float tIn = 0f;
        while (tIn < 0.4f)
        {
            tIn += Time.unscaledDeltaTime;
            bannerTimeContainer.style.opacity = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tIn / 0.4f));
            yield return null;
        }
        bannerTimeContainer.style.opacity = 1f;

        yield return new WaitForSecondsRealtime(2.2f);

        float tOut = 0f;
        while (tOut < 0.6f)
        {
            tOut += Time.unscaledDeltaTime;
            bannerTimeContainer.style.opacity = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(tOut / 0.6f));
            yield return null;
        }

        bannerTimeContainer.RemoveFromHierarchy();
        bannerTimeContainer = null;
        rotinaBannerTime = null;
    }

    public void AtivarHUDPartida()
    {
        if (telaHUDPartida != null)
        {
            if (telaInicial != null) telaInicial.style.display = DisplayStyle.None;
            if (telaMenu != null) telaMenu.style.display = DisplayStyle.None;
            if (telaSelect != null) telaSelect.style.display = DisplayStyle.None;
            if (telaOptions != null) telaOptions.style.display = DisplayStyle.None;
            if (telaCustom != null) telaCustom.style.display = DisplayStyle.None;
            if (telaLobby != null) telaLobby.style.display = DisplayStyle.None;
            if (telaParty != null) telaParty.style.display = DisplayStyle.None;
            if (telaCustomL != null) telaCustomL.style.display = DisplayStyle.None;
            if (telaPrincipal != null) telaPrincipal.style.display = DisplayStyle.None;
            if (telaMapa != null) telaMapa.style.display = DisplayStyle.None;
            if (telaConfig != null) telaConfig.style.display = DisplayStyle.None;
            ManterViewportAtivo();
            telaHUDPartida.style.display = DisplayStyle.Flex;
        }
    }
    public void AtualizarHUD(int segundos, int rodada, int mal, int bem)
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        if (root == null) return;

        Label lblTempo = root.Q<Label>("time_text");
        if (lblTempo != null)
        {
            int minutos = segundos / 60;
            int secs = segundos % 60;
            lblTempo.text = $"{minutos:00}:{secs:00}";
        }
        Label lblPlacar = root.Q<Label>("score_text");
        if (lblPlacar != null)
        {
            lblPlacar.text = $"{mal} / {bem}";
        }

        AtualizarSpritesEquipesUI(root);
    }
    private void AtualizarSpritesEquipesUI(VisualElement root)
    {
        if (LobbyManager.Singleton == null || LobbyManager.Singleton.spritesPersonagens == null)
            return;

        VisualElement[] imagensPegadores = new VisualElement[2];
        imagensPegadores[0] = root.Q<VisualElement>("Pegador_1");
        imagensPegadores[1] = root.Q<VisualElement>("Pegador_2");

        VisualElement[] imagensVitimas = new VisualElement[2];
        imagensVitimas[0] = root.Q<VisualElement>("Vitima_1");
        imagensVitimas[1] = root.Q<VisualElement>("Vitima_2");

        for (int i = 0; i < imagensPegadores.Length; i++)
            ConfigurarImagemEquipe(imagensPegadores[i], null);

        for (int i = 0; i < imagensVitimas.Length; i++)
            ConfigurarImagemEquipe(imagensVitimas[i], null);

        int indicePegador = 0;
        int indiceVitima = 0;

        foreach (var jogador in LobbyManager.Singleton.slotsJogadores)
        {
            if (!jogador.IsOccupied) continue;

            Sprite[] sprites = LobbyManager.Singleton.spritesPersonagens;
            if (jogador.PersonagemIndex < 0 || jogador.PersonagemIndex >= sprites.Length)
                continue;

            Sprite sprite = sprites[jogador.PersonagemIndex];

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

    private void ConfigurarImagemEquipe(VisualElement elemento, Sprite sprite)
    {
        if (elemento == null) return;

        if (sprite == null)
        {
            elemento.style.backgroundImage = StyleKeyword.None;
            elemento.style.display = DisplayStyle.None;
            return;
        }

        elemento.style.backgroundImage = new StyleBackground(sprite);
        elemento.style.display = DisplayStyle.Flex;
    }

    public void ExibirTelaVitoria(string vencedor, int mal, int bem)
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;

        if (root == null) return;

        Label lblVencedor = root.Q<Label>("TextoVencedor");

        if (telaHUDPartida != null)
            telaHUDPartida.style.display = DisplayStyle.None;

        if (telaHUDVitoria != null)
            telaHUDVitoria.style.display = DisplayStyle.None;

        Label lblFim = root.Q<Label>("Fim");
        if (lblFim != null)
            lblFim.style.color = Color.white;

        if (lblVencedor != null)
        {
            lblVencedor.text = $"Vencedor: {vencedor}";
            lblVencedor.style.color = Color.white;
        }

        Label lblPlacar = root.Q<Label>("TextoPlacarFinal");
        if (lblPlacar != null)
        {
            lblPlacar.text = $"{mal} / {bem}";
            lblPlacar.style.color = Color.white;
        }

        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        AberturaVideo player = GetComponent<AberturaVideo>();
        if (player == null)
            player = gameObject.AddComponent<AberturaVideo>();

        player.ReproduzirVideo(
            root,
            videoVitoria,
            "Vitoria.mp4",
            () =>
            {
                if (telaHUDVitoria != null)
                    telaHUDVitoria.style.display = DisplayStyle.Flex;
            },
            elementoPorCima: telaHUDVitoria,
            manterUltimoFrame: true);
    }

    private void ConfigurarStatusConexao(VisualElement root)
    {
        VisualElement enterLobby = root.Q<VisualElement>("enterLobby");
        if (enterLobby == null)
            return;

        lblStatusConexao = enterLobby.Q<Label>("LblStatusConexao");
        if (lblStatusConexao != null)
            return;

        lblStatusConexao = new Label { name = "LblStatusConexao" };
        lblStatusConexao.style.position = Position.Absolute;
        lblStatusConexao.style.bottom = 45;
        lblStatusConexao.style.alignSelf = Align.Center;
        lblStatusConexao.style.paddingTop = 10;
        lblStatusConexao.style.paddingBottom = 10;
        lblStatusConexao.style.paddingLeft = 22;
        lblStatusConexao.style.paddingRight = 22;
        lblStatusConexao.style.backgroundColor = new Color(0f, 0f, 0f, 0.78f);
        lblStatusConexao.style.borderTopLeftRadius = 10;
        lblStatusConexao.style.borderTopRightRadius = 10;
        lblStatusConexao.style.borderBottomLeftRadius = 10;
        lblStatusConexao.style.borderBottomRightRadius = 10;
        lblStatusConexao.style.fontSize = 24;
        lblStatusConexao.style.unityFontStyleAndWeight = FontStyle.Bold;
        lblStatusConexao.style.unityTextAlign = TextAnchor.MiddleCenter;
        lblStatusConexao.style.display = DisplayStyle.None;
        enterLobby.Add(lblStatusConexao);
    }

    private void AoAlterarDadosConexao(ChangeEvent<string> evt)
    {
        ExibirStatusConexao(null, Color.white);
        AtualizarEstadoBotaoEntrar();
    }

    private bool DadosConexaoValidos(out string ip, out ushort porta)
    {
        ip = inputIP != null ? inputIP.value?.Trim() : string.Empty;
        string portaStr = inputPorta != null ? inputPorta.value?.Trim() : string.Empty;
        porta = 0;

        if (string.IsNullOrEmpty(ip))
            return false;

        bool ipValido = ip.Equals("localhost", System.StringComparison.OrdinalIgnoreCase) ||
                        System.Net.IPAddress.TryParse(ip, out _);
        if (!ipValido)
            return false;

        if (!ushort.TryParse(portaStr, out porta) || porta == 0)
            return false;

        return true;
    }

    private void AtualizarEstadoBotaoEntrar()
    {
        if (Entrar == null)
            return;

        bool habilitar = !conectandoComoCliente && DadosConexaoValidos(out _, out _);
        Entrar.SetEnabled(habilitar);
        Entrar.style.opacity = habilitar ? 1f : 0.5f;
    }

    private void ExibirStatusConexao(string mensagem, Color cor)
    {
        if (lblStatusConexao == null)
            return;

        if (string.IsNullOrEmpty(mensagem))
        {
            lblStatusConexao.text = string.Empty;
            lblStatusConexao.style.display = DisplayStyle.None;
            return;
        }

        lblStatusConexao.text = mensagem;
        lblStatusConexao.style.color = cor;
        lblStatusConexao.style.display = DisplayStyle.Flex;
    }

    private void ConectarComoCliente(ClickEvent evt)
    {
        if (conectandoComoCliente || (Entrar != null && !Entrar.enabledSelf))
            return;

        if (NetworkManager.Singleton == null || !DadosConexaoValidos(out string enderecoIP, out ushort porta))
            return;

        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport == null)
            return;

        if (enderecoIP.Equals("localhost", System.StringComparison.OrdinalIgnoreCase))
            enderecoIP = "127.0.0.1";

        transport.SetConnectionData(enderecoIP, porta);
        StartCoroutine(RotinaConectarCliente(evt));
    }

    private System.Collections.IEnumerator RotinaConectarCliente(ClickEvent evt)
    {
        conectandoComoCliente = true;
        AtualizarEstadoBotaoEntrar();
        ExibirStatusConexao("Conectando à sala...", new Color(1f, 0.9f, 0.4f));

        if (!NetworkManager.Singleton.StartClient())
        {
            conectandoComoCliente = false;
            ExibirStatusConexao("Nenhuma sala encontrada nesse IP e Porta.", new Color(1f, 0.35f, 0.35f));
            AtualizarEstadoBotaoEntrar();
            yield break;
        }

        float tempoRestante = 4.0f;
        while (tempoRestante > 0f &&
               NetworkManager.Singleton != null &&
               NetworkManager.Singleton.IsClient &&
               !NetworkManager.Singleton.IsConnectedClient)
        {
            tempoRestante -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
        {
            conectandoComoCliente = false;
            ExibirStatusConexao(null, Color.white);
            AtualizarEstadoBotaoEntrar();
            AbrirCustomL(evt);
            yield break;
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        conectandoComoCliente = false;
        ExibirStatusConexao("Nenhuma sala encontrada nesse IP e Porta.", new Color(1f, 0.35f, 0.35f));
        AtualizarEstadoBotaoEntrar();
    }
    public void ExibirLobby()
    {
        GetComponent<AberturaVideo>()?.PararVideo();

        VisualElement[] esconder =
        {
        telaInicial, telaMenu, telaSelect, telaOptions, telaCustom,
        telaHUDPartida, telaHUDVitoria
    };

        foreach (VisualElement t in esconder)
        {
            if (t != null)
                t.style.display = DisplayStyle.None;
        }

        ManterViewportAtivo();

        if (telaCustomL != null)
        {
            telaCustomL.style.display = DisplayStyle.Flex;
            telaAtual = telaCustomL;
        }

        if (telaPrincipal != null)
            MostrarSubTela(telaPrincipal);

        if (LobbyManager.Singleton != null)
            LobbyManager.Singleton.MostrarUILobbyLocalmente();
    }

    private void VoltarMenuPrincipal(ClickEvent evt)
    {
        GetComponent<AberturaVideo>()?.PararVideo();

        if (telaHUDVitoria != null) telaHUDVitoria.style.display = DisplayStyle.None;
        if (telaHUDPartida != null) telaHUDPartida.style.display = DisplayStyle.None;
        if (telaCustomL != null) telaCustomL.style.display = DisplayStyle.None;

        if (LobbyManager.Singleton != null)
        {
            LobbyManager.Singleton.VoltarAoMenuDesconectando();
            return;
        }

        StartCoroutine(RotinaShutdownSemLobbyEMenu());
    }

    private System.Collections.IEnumerator RotinaShutdownSemLobbyEMenu()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        while (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            yield return null;

        yield return null;

        if (NetworkManager.Singleton != null)
            Destroy(NetworkManager.Singleton.gameObject);

        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
        Destroy(gameObject);
    }

    private void VoltarParaLobby(ClickEvent evt)
    {
        if (LobbyManager.Singleton != null)
            LobbyManager.Singleton.SolicitarVoltaAoLobby();
        else
            ExibirLobby();
    }
}