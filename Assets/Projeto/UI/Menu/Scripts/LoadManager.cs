
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.Video;

public class LoadManager : MonoBehaviour
{
    
    [SerializeField] private string cenaCarregar;

    [SerializeField] private VideoPlayer videoPlayer;

    private bool videoFim = false;
    private bool progressFim = false;
    private bool notificouConclusao = false;

    private ProgressBar progressBar;

    private void Start()
    {
        UIDocument uiDocument = GetComponent<UIDocument>();

        if (uiDocument == null)
        {
            Debug.LogError("UIDocument não encontrado!");
            return;
        }

        VisualElement root = uiDocument.rootVisualElement;

        progressBar = root.Q<ProgressBar>("Barra");

        if (progressBar == null)
        {
            Debug.LogError("ProgressBar 'Barra' não encontrada!");
            return;
        }

        if (videoPlayer == null)
        {
            Debug.LogError("VideoPlayer não configurado!");
            return;
        }

        progressBar.value = 0;

        videoPlayer.loopPointReached += VideoFim;

        videoPlayer.Play();

        StartCoroutine(CarregarCena());
    }

    private IEnumerator CarregarCena()
    {
        float tempoDecorrido = 0f;

        float duracaoEstimada = (float)videoPlayer.length;

        if (duracaoEstimada <= 0f)
            duracaoEstimada = 4f;

        while (tempoDecorrido < duracaoEstimada && !videoFim)
        {
            tempoDecorrido += Time.deltaTime;

            float progresso =
                Mathf.Clamp01(tempoDecorrido / duracaoEstimada) * 100f;

            progressBar.value = progresso;

            yield return null;
        }

        progressFim = true;

        progressBar.value = 100f;

        VerificarFim();
    }

    private void VideoFim(VideoPlayer player)
    {
        videoFim = true;

        VerificarFim();
    }

    private void VerificarFim()
    {
        if (!videoFim || !progressFim || notificouConclusao)
            return;

        notificouConclusao = true;

     
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            if (LobbyManager.Singleton == null)
            {
                Debug.LogError("LobbyManager não encontrado!");

                notificouConclusao = false;
                return;
            }

           
            LobbyManager.Singleton.InformarCarregamentoLocalConcluido();

            Debug.Log("Jogador terminou a tela de carregamento.");
        }
        else
        {
            if (!string.IsNullOrEmpty(cenaCarregar))
            {
                SceneManager.LoadScene(cenaCarregar);
            }
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= VideoFim;
        }
    }
}
