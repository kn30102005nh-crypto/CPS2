using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

/// <summary>
/// CHỈ hiển thị data từ Firebase — KHÔNG điều khiển motor.
/// Việc điều khiển (Start/Stop/SpeedUp/SpeedDown) do MQTTManager đảm nhiệm.
/// Dùng REST API polling → chạy được trong Unity Editor, không cần Firebase SDK WebSocket.
/// </summary>
public class DashboardManager : MonoBehaviour
{
    // ================================================================
    //  FIREBASE CONFIG
    // ================================================================
    [Header("Firebase Config")]
    public string firebaseUrl  = "https://cpsv20-c4744-default-rtdb.firebaseio.com";
    public string devicePath   = "devices/esp32_1";
    public float  pollInterval = 0.5f;

    // ================================================================
    //  METRIC CARDS
    // ================================================================
    [Header("Metric Cards")]
    public TextMeshProUGUI tempText;
    public TextMeshProUGUI rpmText;
    public TextMeshProUGUI runtimeText;
    public TextMeshProUGUI targetText;

    // ================================================================
    //  INFO PANEL
    // ================================================================
    [Header("Info Panel")]
    public TextMeshProUGUI motorStateText;
    public TextMeshProUGUI errRpmText;
    public TextMeshProUGUI jitterText;
    public TextMeshProUGUI stateText;

    // ================================================================
    //  START
    // ================================================================
    private void Start()
    {
        StartCoroutine(PollFirebase());
    }

    // ================================================================
    //  POLLING
    // ================================================================
    private IEnumerator PollFirebase()
    {
        string url = $"{firebaseUrl}/{devicePath}.json";

        while (true)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.timeout = 5;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                    ParseAndUpdateUI(req.downloadHandler.text);
                else
                    Debug.LogWarning($"[Dashboard] GET lỗi: {req.error}");
            }

            yield return new WaitForSeconds(pollInterval);
        }
    }

    // ================================================================
    //  PARSE & CẬP NHẬT UI
    // ================================================================
    private void ParseAndUpdateUI(string json)
    {
        try
        {
            DeviceData d = JsonUtility.FromJson<DeviceData>(json);
            if (d == null) return;

            SetText(tempText,       $"{d.temperature:F1} °C");
            SetText(rpmText,        $"{d.rpm:F0} RPM");
            SetText(runtimeText,    FormatRuntime((int)d.runtime));
            SetText(targetText,     $"{d.targetRPM:F0} RPM");  // lệnh Unity đang đặt
            SetText(motorStateText, string.IsNullOrEmpty(d.motorState) ? "--" : d.motorState);
            SetText(errRpmText,     $"{d.errRPM:F1} RPM");
            SetText(jitterText,     $"{d.jitter:F2}");
            SetText(stateText,      string.IsNullOrEmpty(d.state) ? "--" : d.state);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[Dashboard] Parse lỗi: {e.Message}");
        }
    }

    // ================================================================
    //  HELPER
    // ================================================================
    private string FormatRuntime(int totalSec)
    {
        if (totalSec <= 0) return "0 s";
        int h = totalSec / 3600;
        int m = (totalSec % 3600) / 60;
        int s = totalSec % 60;
        if (h > 0) return $"{h:D2}:{m:D2}:{s:D2}";
        if (m > 0) return $"{m:D2}:{s:D2}";
        return $"{s} s";
    }

    private void SetText(TextMeshProUGUI obj, string value)
    {
        if (obj != null) obj.text = value;
    }

    // ================================================================
    //  DATA MODEL — khớp key Firebase từ Node.js
    // ================================================================
    [System.Serializable]
    private class DeviceData
    {
        public float  rpm;
        public float  temperature;
        public float  targetRPM;     // lệnh Unity đang đặt (không bị ghi đè)
        public float  tar_r_actual;  // giá trị ESP32 đang thực thi
        public float  runtime;
        public float  errRPM;
        public float  jitter;
        public string motorState;
        public string state;
    }
}