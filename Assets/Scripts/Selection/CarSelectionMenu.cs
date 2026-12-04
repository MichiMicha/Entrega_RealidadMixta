using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class CarSelectionMenu : MonoBehaviour
{
    [SerializeField] private CarCatalog catalog;
    [Tooltip("Objeto vacío donde aparecen y giran los carros.")]
    [SerializeField] private Transform previewAnchor;
    [SerializeField] private TMP_Text carNameText;
    [SerializeField] private TMP_Text counterText;   // opcional: "2 / 4"
    [SerializeField] private TMP_Text hintText;      // opcional: ayuda de controles
    [SerializeField] private string nextScene = "2_Tutorial";
    [SerializeField] private string backScene = "1_Inicio";
    [SerializeField] private float spinSpeed = 30f;

    private GameObject[] previews;
    private int index;
    private bool loading;

    private ArduinoController arduino;
    // Empiezan en true: hay que soltar pedales y botón antes de que cuenten
    // (así el CICLO con el que se eligió "Jugar" en el menú no elige carro solo).
    private bool brakeHeld = true, throttleHeld = true, confirmHeld = true, backHeld = true;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        arduino = FindAnyObjectByType<ArduinoController>();
        BuildPreviews();

        if (previews.Length > 0) Show(Mathf.Clamp(CarSelection.Index, 0, previews.Length - 1));

        //prueba diagnostico estado
        BaseInputModule module = EventSystem.current != null ? EventSystem.current.GetComponent<BaseInputModule>() : null;
        Debug.Log($"[CarSelectionMenu] carros cargados: {previews.Length} | " +
          $"EventSystem: {(EventSystem.current != null ? "sí" : "NO HAY")} | " +
          $"módulo: {(module != null ? module.GetType().Name : "ninguno")}");
        if (previews.Length == 0) Debug.LogError("[CarSelectionMenu] El catálogo está vacío o sin asignar: por eso no responde nada.");

    }

    void Update()
    {
        if (loading || previews.Length == 0) return;

        // Ningún botón debe quedar seleccionado: si lo está, el ArduinoController
        // usaría los pedales para moverse entre botones en vez de cambiar de carro.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (previewAnchor != null)
            previewAnchor.Rotate(0f, spinSpeed * Time.unscaledDeltaTime, 0f, Space.World);

        if (hintText != null)
            hintText.text = $"Cambiar: {ControlText.Name(GameAction.PrevCar)} / {ControlText.Name(GameAction.NextCar)}\n" +
                            $"Elegir: {ControlText.Name(GameAction.Confirm)}";

        ReadInput();
    }

    void ReadInput()
    {
        bool left = false, right = false, confirm = false, back = false;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
             left |= kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
              right |= kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
             confirm |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
             back |= kb.escapeKey.wasPressedThisFrame;
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            left |= pad.dpad.left.wasPressedThisFrame;
            right |= pad.dpad.right.wasPressedThisFrame;
            confirm |= pad.buttonSouth.wasPressedThisFrame;
            back |= pad.buttonEast.wasPressedThisFrame;
        }

        ArduinoSerial serial = ArduinoSerial.Instance;
        if (arduino != null && serial != null && serial.IsConnected)
        {
            left |= PedalPressed(arduino.brake.value, ref brakeHeld);       // freno = anterior
            right |= PedalPressed(arduino.throttle.value, ref throttleHeld); // acelerar = siguiente

            bool cycle = serial.GetRaw(arduino.cycleButtonIndex) > 0;
            bool backBtn = serial.GetRaw(arduino.backButtonIndex) > 0;
            confirm |= cycle && !confirmHeld;
            back |= backBtn && !backHeld;
            confirmHeld = cycle;
            backHeld = backBtn;
        }

        if (left) Previous();
        else if (right) Next();
        else if (confirm) Confirm();
        else if (back) Back();
    }

    // Misma histéresis que usa ArduinoController en los menús.
    bool PedalPressed(float value, ref bool held)
    {
        bool now = value > (held ? arduino.pedalReleaseAt : arduino.pedalPressAt);
        bool pressed = now && !held;
        held = now;
        return pressed;
    }

    // ---------- Públicos: también sirven para los botones del Canvas (OnClick) ----------

    public void Previous() { if (previews.Length > 0) Show((index - 1 + previews.Length) % previews.Length); }
    public void Next()     { if (previews.Length > 0) Show((index + 1) % previews.Length); }

    public void Confirm()
    {
        if (loading || previews.Length == 0) return;
        loading = true;
        CarSelection.Index = index;
        SceneManager.LoadScene(nextScene);
    }

    public void Back()
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadScene(backScene);
    }

    // ---------- Vista previa ----------

    void Show(int i)
    {
        index = i;
        for (int k = 0; k < previews.Length; k++)
            if (previews[k] != null) previews[k].SetActive(k == index);

        if (carNameText != null) carNameText.text = catalog.Get(index).displayName;
        if (counterText != null) counterText.text = $"{index + 1} / {previews.Length}";
    }

    void BuildPreviews()
    {
        int n = catalog != null ? catalog.Count : 0;
        previews = new GameObject[n];
        for (int i = 0; i < n; i++)
            if (catalog.cars[i].prefab != null) previews[i] = CreateVisualOnly(catalog.cars[i].prefab);
    }

    /// <summary>
    /// Copia del carro solo con la malla: sin scripts, físicas ni cámaras.
    /// Se instancia bajo un padre APAGADO para que VehiclePawn y compañía nunca ejecuten Awake.
    /// </summary>
    GameObject CreateVisualOnly(GameObject prefab)
    {
        GameObject holder = new GameObject("_holder");
        holder.SetActive(false);
        GameObject car = Instantiate(prefab, holder.transform);

        // Primero los scripts que NO son UI (InputHint depende del texto, así que ese texto va después)...
        foreach (MonoBehaviour m in car.GetComponentsInChildren<MonoBehaviour>(true))
          if (!(m is Graphic)) DestroyImmediate(m);

        // ...y luego los textos e imágenes de UI (TextMeshProUGUI hereda de Graphic).
        RemoveAll<Graphic>(car);
        RemoveAll<Rigidbody>(car);
        RemoveAll<WheelCollider>(car);
        RemoveAll<Collider>(car);
        RemoveAll<Camera>(car);
        RemoveAll<AudioListener>(car);
        RemoveAll<AudioSource>(car);

        car.transform.SetParent(previewAnchor, false);
        car.transform.localPosition = Vector3.zero;
        car.transform.localRotation = Quaternion.identity;
        car.SetActive(false); // Show() decide cuál se ve
        Destroy(holder);
        return car;
    }

    static void RemoveAll<T>(GameObject root) where T : Component
    {
        foreach (T c in root.GetComponentsInChildren<T>(true)) DestroyImmediate(c);
    }
}