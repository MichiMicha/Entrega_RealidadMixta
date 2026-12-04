using UnityEngine;

// Orden -50: su Start corre ANTES que el Start de Simulate, así el carro ya existe
// cuando Simulate busca los ISimulable de la escena.
[DefaultExecutionOrder(-50)]
public class CarSpawner : MonoBehaviour
{
    [SerializeField] private CarCatalog catalog;
    [Tooltip("Donde aparece el carro. Vacío = la posición de este objeto.")]
    [SerializeField] private Transform spawnPoint;

    void Start()
    {
        CarCatalog.CarOption option = catalog != null ? catalog.Get(CarSelection.Index) : null;
        if (option == null || option.prefab == null)
        {
            Debug.LogError("[CarSpawner] Falta el catálogo o el prefab del carro elegido.");
            return;
        }

        Transform at = spawnPoint != null ? spawnPoint : transform;
        Instantiate(option.prefab, at.position, at.rotation);
    }
}