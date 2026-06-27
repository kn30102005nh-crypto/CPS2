using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using XCharts.Runtime;

/// <summary>
/// Công thức HI theo báo cáo (cập nhật):
///   damage_temp   = clamp(temp / maxTemp)     × 0.3
///   damage_errRPM = clamp(errRPM / maxErrRPM) × 0.5
///   damage_jitter = clamp(jitter / maxJitter)  × 0.2
///   degradation   = tổng 3 damage
///   HI            = 1 - degradation
///   RUL           = baseLifeHours × HI^k
/// </summary>
public class ChartManager : MonoBehaviour
{
    [Header("Firebase Config")]
    public string firebaseUrl = "https://cpsv20-c4744-default-rtdb.firebaseio.com";
    public string devicePath  = "devices/esp32_1";

    [Header("Charts")]
    public LineChart hiChart;
    public LineChart rulChart;

    [Header("Ngưỡng cảm biến")]
    public float maxTemp   = 60f;   // °C
    public float maxErrRPM = 30f;   // RPM
    public float maxJitter = 10f;   // ms

    [Header("Tham số RUL")]
    public float baseLifeHours = 20000f;  // giờ — tuổi thọ NEMA17
    public float exponentK     = 1.5f;    // RUL giảm nhanh khi HI thấp

    [Header("Trọng số HI (tổng = 1.0)")]
    public float weightTemp   = 0.3f;   // 30%
    public float weightErrRPM = 0.5f;   // 50%
    public float weightJitter = 0.2f;   // 20%

    [Header("Chart")]
    public float chartInterval = 5f;

    private float maxDegradationSeen = 0f;
    private string DeviceUrl => $"{firebaseUrl}/{devicePath}";

    // ================================================================
    //  START
    // ================================================================
    private void Start()
    {
        SetupChart(hiChart,  "HI",  0f, 1f);
        SetupChart(rulChart, "RUL", 0f, baseLifeHours);
        StartCoroutine(PollAndUpdate());
    }

    private void SetupChart(LineChart chart, string name, float yMin, float yMax)
    {
        if (chart == null) return;
        chart.ClearData();
        chart.RemoveData();
        chart.SetMaxCache(50);
        chart.AddSerie<Line>(name);
        var y = chart.GetChartComponent<YAxis>();
        y.minMaxType = Axis.AxisMinMaxType.Custom;
        y.min = yMin;
        y.max = yMax;
    }

    // ================================================================
    //  POLLING
    // ================================================================
    private IEnumerator PollAndUpdate()
    {
        while (true)
        {
            yield return StartCoroutine(FetchAndCalculate());
            yield return new WaitForSeconds(chartInterval);
        }
    }

    private IEnumerator FetchAndCalculate()
    {
        using (UnityWebRequest req = UnityWebRequest.Get($"{DeviceUrl}.json"))
        {
            req.timeout = 5;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[Chart] GET lỗi: {req.error}");
                yield break;
            }

            try
            {
                DeviceData d = JsonUtility.FromJson<DeviceData>(req.downloadHandler.text);
                if (d == null) yield break;

                // ── Tính damage từng feature ──────────────────────────
                float damageTemp   = Mathf.Clamp01(d.temperature / maxTemp);
                float damageErrRPM = Mathf.Clamp01(d.errRPM      / maxErrRPM);
                float damageJitter = Mathf.Clamp01(d.jitter       / maxJitter);

                // ── Tính degradation ──────────────────────────────────
                float degradation = weightTemp    * damageTemp
                                  + weightErrRPM  * damageErrRPM
                                  + weightJitter  * damageJitter;

                // RUL chỉ giảm, không tăng
                if (degradation > maxDegradationSeen)
                    maxDegradationSeen = degradation;
                else
                    degradation = maxDegradationSeen;

                // ── HI & RUL ─────────────────────────────────────────
                float hi  = Mathf.Clamp01(1f - degradation);
                float rul = baseLifeHours * Mathf.Pow(hi, exponentK);
                rul = Mathf.Clamp(rul, 0f, baseLifeHours);

                Debug.Log($"[Chart] HI:{hi:F3} ({hi*100:F1}%) | RUL:{rul:F0}h | " +
                          $"temp={d.temperature:F1}°C({damageTemp:F3}) " +
                          $"errRPM={d.errRPM:F2}({damageErrRPM:F3}) " +
                          $"jitter={d.jitter:F3}ms({damageJitter:F3}) " +
                          $"degradation={degradation:F4}");

                // ── Cập nhật Chart ────────────────────────────────────
                string label = DateTime.Now.ToString("HH:mm:ss");

                hiChart.AddXAxisData(label);
                hiChart.AddData(0, hi);
                UpdateHIColor(hi);

                rulChart.AddXAxisData(label);
                rulChart.AddData(0, rul);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Chart] Parse lỗi: {ex.Message}");
            }
        }
    }

    // ================================================================
    //  MÀU HI
    // ================================================================
    private void UpdateHIColor(float hi)
    {
        var serie = hiChart.GetSerie(0);
        if (serie == null) return;

        if (hi >= 0.8f)
            serie.lineStyle.color = new Color(0f, 0.78f, 0f);   // Xanh
        else if (hi >= 0.5f)
            serie.lineStyle.color = new Color(1f, 0.65f, 0f);   // Cam
        else
            serie.lineStyle.color = new Color(1f, 0f, 0f);      // Đỏ
    }

    // ================================================================
    //  DATA MODEL
    // ================================================================
    [System.Serializable]
    private class DeviceData
    {
        public float temperature;
        public float errRPM;
        public float jitter;
    }
    public void ResetData()
{
    maxDegradationSeen = 0f;

    if (hiChart != null)  { hiChart.ClearData();  hiChart.RemoveData();  SetupChart(hiChart,  "HI",  0f, 1f); }
    if (rulChart != null) { rulChart.ClearData(); rulChart.RemoveData(); SetupChart(rulChart, "RUL", 0f, baseLifeHours); }

    Debug.Log("[Chart] Đã reset HI/RUL về 0.");
}
}