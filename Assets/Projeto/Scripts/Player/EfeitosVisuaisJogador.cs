using UnityEngine;

/// <summary>
/// Controla efeitos visuais no jogador (atordoamento por Stun e coleta de PowerUp).
/// </summary>
public class EfeitosVisuaisJogador : MonoBehaviour
{
    private PlayerMovement movimento;
    private ParticleSystem particulasStun;
    private Transform suporteStun;
    private bool stunAtivo;

    private void Awake()
    {
        movimento = GetComponent<PlayerMovement>();
        CriarParticulasStun();
    }

    private void OnEnable()
    {
        if (movimento != null)
            movimento.atordoado.OnValueChanged += AoMudarAtordoado;
    }

    private void OnDisable()
    {
        if (movimento != null)
            movimento.atordoado.OnValueChanged -= AoMudarAtordoado;
    }

    private void Start()
    {
        if (movimento != null)
            AplicarStun(movimento.atordoado.Value);
    }

    private void Update()
    {
        if (stunAtivo && suporteStun != null)
            suporteStun.Rotate(Vector3.up, 220f * Time.deltaTime, Space.Self);
    }

    private void AoMudarAtordoado(bool antigo, bool novo)
    {
        AplicarStun(novo);
    }

    private void AplicarStun(bool ativo)
    {
        stunAtivo = ativo;
        if (particulasStun == null)
            return;

        if (ativo)
        {
            if (!particulasStun.isPlaying)
                particulasStun.Play();
        }
        else
        {
            particulasStun.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void CriarParticulasStun()
    {
        GameObject obj = new GameObject("VFX_Stun");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 2.15f, 0f);
        suporteStun = obj.transform;

        particulasStun = obj.AddComponent<ParticleSystem>();
        particulasStun.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particulasStun.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = 0.45f;
        main.startSpeed = 0.4f;
        main.startSize = 0.22f;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.9f, 0.2f, 1f),
            new Color(0.2f, 0.95f, 1f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var emission = particulasStun.emission;
        emission.rateOverTime = 18f;

        var shape = particulasStun.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.45f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null)
        {
            Material mat = new Material(shader);
            mat.color = Color.white;
            renderer.sharedMaterial = mat;
        }
    }

    public static void SpawnarBurstColeta(Vector3 posicao)
    {
        GameObject obj = new GameObject("VFX_ColetaPowerUp");
        obj.transform.position = posicao + Vector3.up * 0.5f;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = 0.55f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.2f, 1f, 0.85f, 1f),
            new Color(1f, 0.92f, 0.3f, 1f));
        main.gravityModifier = 0.6f;

        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null)
        {
            Material mat = new Material(shader);
            mat.color = Color.white;
            renderer.sharedMaterial = mat;
        }

        ps.Play();
        Destroy(obj, 1.2f);
    }
}
