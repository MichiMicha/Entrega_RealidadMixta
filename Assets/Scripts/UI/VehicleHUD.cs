
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VehicleHUD : MonoBehaviour
{
    [Header("Vehiculo")]
    public VehiclePawn vehicle;

    [Header("Velocimetro")]
    public TMP_Text speedText;
    public TMP_Text unitText;
    public RectTransform needle;

    [Tooltip("Velocidad maxima mostrada en el velocimetro")]
    public float maxSpeedKmh = 240f;

    [Tooltip("Angulo inicial de la aguja")]
    public float minNeedleAngle = 135f;

    [Tooltip("Angulo final de la aguja")]
    public float maxNeedleAngle = -135f;

    [Header("Informacion secundaria")]
    public TMP_Text headingText;
    public TMP_Text inputText;
    public TMP_Text viewText;

    [Header("Indicadores opcionales")]
    public RectTransform throttleFill;
    public RectTransform steerFill;

    static readonly string[] directions =
    {
        "N", "NE", "E", "SE", "S", "SO", "O", "NO"
    };

    void LateUpdate()
    {
        if (vehicle == null)
            return;

        // VELOCIDAD
        float speedKmh = Mathf.Abs(vehicle.Speed) * 3.6f;

        if (speedText != null)
            speedText.text = Mathf.RoundToInt(speedKmh).ToString("00");

        if (unitText != null)
            unitText.text = "km/h";

        // AGUJA DEL VELOCIMETRO
        float normalizedSpeed = Mathf.Clamp01(
            speedKmh / Mathf.Max(1f, maxSpeedKmh)
        );

        if (needle != null)
        {
            float angle = Mathf.Lerp(
                minNeedleAngle,
                maxNeedleAngle,
                normalizedSpeed
            );

            needle.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // RUMBO
        float angleHeading = Mathf.Repeat(vehicle.heading, 360f);

        if (headingText != null)
        {
            headingText.text =
                $"{directions[Mathf.RoundToInt(angleHeading / 45f) % 8]} " +
                $"{angleHeading:000}°";
        }

        // ACELERADOR Y TIMON
        SetBar(throttleFill, vehicle.throttle - vehicle.brake, true);
        SetBar(steerFill, vehicle.steer, false);

        // DISPOSITIVO DE CONTROL
        if (inputText != null)
        {
            ArduinoSerial arduino = ArduinoSerial.Instance;

            if (InputScheme.Current == ControlScheme.Arduino)
            {
                inputText.text =
                    arduino != null && arduino.IsConnected
                    ? $"ARDUINO {arduino.ConnectedPort}"
                    : "ARDUINO";
            }
            else
            {
                inputText.text = ControlText.DeviceName().ToUpperInvariant();
            }
        }

        // CAMARA ACTUAL
        if (viewText != null &&
            vehicle.views != null &&
            vehicle.views.Length > 0 &&
            vehicle.CurrentView >= 0 &&
            vehicle.CurrentView < vehicle.views.Length)
        {
            viewText.text = vehicle.views[vehicle.CurrentView].name;
        }
    }

    void SetBar(RectTransform fill, float value, bool vertical)
    {
        if (fill == null)
            return;

        value = Mathf.Clamp(value, -1f, 1f);

        float from = Mathf.Min(0.5f, 0.5f + value / 2f);
        float to = Mathf.Max(0.5f, 0.5f + value / 2f);

        fill.anchorMin = vertical
            ? new Vector2(0f, from)
            : new Vector2(from, 0f);

        fill.anchorMax = vertical
            ? new Vector2(1f, to)
            : new Vector2(to, 1f);
    }
}
