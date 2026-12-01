using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.Video;

/// <summary>
/// Reproduz vídeos de abertura e vitória em tela cheia com fade-out suave para a UI.
/// </summary>
public class AberturaVideo : MonoBehaviour
{
    private static bool aberturaJaExibida;

    [Header("Vídeo de Abertura")]
    [SerializeField] private VideoClip videoAbertura;
    [SerializeField] private string nomeArquivoStreamingAssets = "Abertura.mp4";
    [SerializeField] private float duracaoFade = 1.0f;
    [SerializeField] private bool permitirPular = true;

    private VideoPlayer videoPlayer;
    private AudioSource audioSource;
    private RenderTexture renderTexture;
    private VisualElement overlayRoot;
    private Image imagemVideo;
    private bool encerrando;
    private bool videoTerminou;
    private Coroutine rotinaAtual;

    public void IniciarSeNecessario(VisualElement uiRoot, VideoClip clipOpcional = null)
    {
        if (aberturaJaExibida || uiRoot == null)
            return;

        aberturaJaExibida = true;
        ReproduzirVideo(uiRoot, clipOpcional, nomeArquivoStreamingAssets, null);
    }

    public void ReproduzirVideo(
        VisualElement uiRoot,
        VideoClip clipOpcional,
        string arquivoStreaming,
        System.Action aoFinalizar,
        VisualElement elementoPorCima = null,
        bool manterUltimoFrame = false)
    {
        if (uiRoot == null)
        {
            aoFinalizar?.Invoke();
            return;
        }

        VideoClip clipParaUsar = clipOpcional != null ? clipOpcional : videoAbertura;
        string caminhoStreaming = System.IO.Path.Combine(Application.streamingAssetsPath, arquivoStreaming);
        bool temClip = clipParaUsar != null;
        bool temArquivo = System.IO.File.Exists(caminhoStreaming);

        if (!temClip && !temArquivo)
        {
            Debug.LogWarning($"[AberturaVideo] Vídeo não encontrado em '{caminhoStreaming}'.");
            aoFinalizar?.Invoke();
            return;
        }

        PararVideo();

        rotinaAtual = StartCoroutine(RotinaReproduzirAbertura(
            uiRoot,
            clipParaUsar,
            temClip ? null : caminhoStreaming,
            aoFinalizar,
            elementoPorCima,
            manterUltimoFrame));
    }

    public void PararVideo()
    {
        if (rotinaAtual != null)
        {
            StopCoroutine(rotinaAtual);
            rotinaAtual = null;
        }

        LimparRecursos();
    }

    private IEnumerator RotinaReproduzirAbertura(
        VisualElement uiRoot,
        VideoClip clipParaUsar,
        string urlFallback,
        System.Action aoFinalizar,
        VisualElement elementoPorCima,
        bool manterUltimoFrame)
    {
        encerrando = false;
        videoTerminou = false;

        CriarOverlayUI(uiRoot, elementoPorCima);
        ConfigurarVideoPlayer(clipParaUsar, urlFallback);

        videoPlayer.Prepare();
        float timeoutPreparo = 5f;
        while (!videoPlayer.isPrepared && timeoutPreparo > 0f)
        {
            timeoutPreparo -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (!videoPlayer.isPrepared)
        {
            LimparRecursos();
            aoFinalizar?.Invoke();
            rotinaAtual = null;
            yield break;
        }

        videoPlayer.Play();

        float tempoDecorrido = 0f;
        while (!videoTerminou && !encerrando)
        {
            tempoDecorrido += Time.unscaledDeltaTime;

            if (permitirPular && tempoDecorrido > 0.5f && UsuarioPediuParaPular())
            {
                if (manterUltimoFrame && videoPlayer.frameCount > 0)
                    videoPlayer.frame = (long)videoPlayer.frameCount - 1;
                break;
            }

            yield return null;
        }

        encerrando = true;
        aoFinalizar?.Invoke();

        if (manterUltimoFrame)
        {
            if (videoPlayer != null)
                videoPlayer.Pause();

            rotinaAtual = null;
            yield break;
        }

        yield return StartCoroutine(FazerFadeOut());

        LimparRecursos();
        rotinaAtual = null;
    }

    private void CriarOverlayUI(VisualElement uiRoot, VisualElement elementoPorCima)
    {
        overlayRoot = new VisualElement
        {
            name = "AberturaVideoOverlay",
            pickingMode = elementoPorCima != null ? PickingMode.Ignore : PickingMode.Position
        };
        overlayRoot.style.position = Position.Absolute;
        overlayRoot.style.left = 0;
        overlayRoot.style.top = 0;
        overlayRoot.style.right = 0;
        overlayRoot.style.bottom = 0;
        overlayRoot.style.backgroundColor = Color.black;
        overlayRoot.style.opacity = 1f;
        overlayRoot.style.justifyContent = Justify.Center;
        overlayRoot.style.alignItems = Align.Center;

        int largura = Mathf.Max(1280, Screen.width);
        int altura = Mathf.Max(720, Screen.height);
        renderTexture = new RenderTexture(largura, altura, 0);

        imagemVideo = new Image
        {
            image = renderTexture,
            scaleMode = ScaleMode.ScaleToFit,
            pickingMode = PickingMode.Ignore
        };
        imagemVideo.style.width = Length.Percent(100);
        imagemVideo.style.height = Length.Percent(100);

        overlayRoot.Add(imagemVideo);

        if (elementoPorCima != null)
            uiRoot.Insert(0, overlayRoot);
        else
        {
            uiRoot.Add(overlayRoot);
            overlayRoot.BringToFront();
        }
    }

    private void ConfigurarVideoPlayer(VideoClip clipParaUsar, string urlFallback)
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = renderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, audioSource);

        if (clipParaUsar != null)
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = clipParaUsar;
        }
        else
        {
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = urlFallback;
        }

        videoPlayer.loopPointReached += AoTerminarVideo;
    }

    private void AoTerminarVideo(VideoPlayer source)
    {
        videoTerminou = true;
    }

    private bool UsuarioPediuParaPular()
    {
        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame ||
             Keyboard.current.spaceKey.wasPressedThisFrame ||
             Keyboard.current.enterKey.wasPressedThisFrame))
        {
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;

        return false;
    }

    private IEnumerator FazerFadeOut()
    {
        if (overlayRoot == null)
            yield break;

        float tempo = 0f;
        float duracao = Mathf.Max(0.1f, duracaoFade);

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            overlayRoot.style.opacity = Mathf.SmoothStep(1f, 0f, t);
            yield return null;
        }

        overlayRoot.style.opacity = 0f;
    }

    private void LimparRecursos()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= AoTerminarVideo;
            videoPlayer.Stop();
            Destroy(videoPlayer);
            videoPlayer = null;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
            Destroy(audioSource);
            audioSource = null;
        }

        if (overlayRoot != null)
        {
            overlayRoot.RemoveFromHierarchy();
            overlayRoot = null;
        }

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }
    }

    private void OnDestroy()
    {
        LimparRecursos();
    }
}
