using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class NavMeshSceneSetup
{
    private static readonly string[] Mapas =
    {
        "Assets/Projeto/Scena/Primeiro Mapa/Cadeia_Dentro.unity",
        "Assets/Projeto/Scena/SegundoMapa/Reformatorio.unity"
    };

    [MenuItem("Fastag/Configurar e Assar NavMesh nos Mapas")]
    public static void BakeAllMaps()
    {
        foreach (string cenaPath in Mapas)
        {
            if (!System.IO.File.Exists(cenaPath))
            {
                Debug.LogWarning($"[NavMeshSceneSetup] Cena não encontrada: {cenaPath}");
                continue;
            }

            Scene cena = EditorSceneManager.OpenScene(cenaPath, OpenSceneMode.Single);
            NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();

            if (surface == null)
            {
                GameObject go = new GameObject("NavMeshSurface");
                surface = go.AddComponent<NavMeshSurface>();
            }

            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);

            Debug.Log($"[NavMeshSceneSetup] NavMesh assado com sucesso em: {cenaPath}");
        }
    }
}
