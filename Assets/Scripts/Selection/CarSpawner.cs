using UnityEngine;

// Orden -50: su Start corre ANTES que el Start de Simulate y del PlayerController.
[DefaultExecutionOrder(-50)]
public class CarSpawner : MonoBehaviour
{
    [SerializeField] private CarCatalog catalog;
    [Tooltip("Donde aparece el carro. Vacío = la posición de este objeto.")]
    [SerializeField] private Transform spawnPoint;
    [Tooltip("El jugador. Vacío = lo busca solo.")]
    [SerializeField] private PlayerController player;
    [Tooltip("Activo: el jugador empieza dentro del carro (como antes). Apagado: el carro solo aparece.")]
    [SerializeField] private bool possessOnSpawn = true;

    void Start()
    {
        if (catalog == null)
        {
            Debug.LogError("[CarSpawner] No hay catálogo asignado.", this);
            return;
        }

        CarCatalog.CarOption option = catalog.Get(CarSelection.Index);
        if (option == null || option.prefab == null)
        {
            Debug.LogError($"[CarSpawner] El catálogo no tiene prefab en el índice {CarSelection.Index}.", this);
            return;
        }

        Transform at = spawnPoint != null ? spawnPoint : transform;
        GameObject car = Instantiate(option.prefab, at.position, at.rotation);

        if (!possessOnSpawn) return;

        VehiclePawn pawn = FindActivePawn(car);
        if (pawn == null)
        {
            Debug.LogError($"[CarSpawner] '{option.displayName}' no tiene un VehiclePawn activo.", car);
            return;
        }

        PlayerController controller = player != null ? player : FindAnyObjectByType<PlayerController>();
        if (controller == null)
        {
            Debug.LogError("[CarSpawner] No hay PlayerController en la escena.", this);
            return;
        }

        controller.Possess(pawn);
    }

    // El prefab trae un VehiclePawn duplicado y apagado en la raíz: hay que tomar el que está activo.
    static VehiclePawn FindActivePawn(GameObject car)
    {
        foreach (VehiclePawn v in car.GetComponentsInChildren<VehiclePawn>(true))
            if (v.isActiveAndEnabled) return v;
        return null;
    }
}