using UnityEngine;

[CreateAssetMenu(fileName = "CarCatalog", menuName = "Juego/Catálogo de carros")]
public class CarCatalog : ScriptableObject
{
    [System.Serializable]
    public class CarOption
    {
        public string displayName = "Carro";
        public GameObject prefab;
    }

    public CarOption[] cars;

    public int Count => cars != null ? cars.Length : 0;

    public CarOption Get(int index)
    {
        if (Count == 0) return null;
        return cars[Mathf.Clamp(index, 0, Count - 1)];
    }
}