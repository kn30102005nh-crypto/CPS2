using UnityEngine;
using XCharts.Runtime;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;

/// <summary>
/// Quản lý chart + CSV. Dùng REST API thay Firebase SDK.
/// ClearData() reset cả ChartManager.maxDegradationSeen.
/// </summary>
public class ChartDataManager : MonoBehaviour
{
    [Header("Charts")]
    public LineChart hiChart;
    public LineChart rulChart;

    [Header("Reference")]
    public ChartManager chartManager;  // kéo DASHBOARD_MANAGER vào đây

    [Header("Firebase Config")]
    public string firebaseUrl = "https://cpsv20-c4744-default-rtdb.firebaseio.com";
    public string devicePath  = "devices/esp32_1";

    private List<string[]> dataList = new List<string[]>();
    private string DeviceUrl => $"{firebaseUrl}/{devicePath}";

    void Start()
    {
        dataList.Add(new string[] {
            "Thoi Gian", "Temperature", "errRPM",
            "Jitter", "Runtime", "HI", "RUL"
        });
    }

    // ================================================================
    //  NÚT XÓA DỮ LIỆU
    // ================================================================
    public void ClearData()
    {
        // Xóa chart hiển thị
        if (hiChart != null)  hiChart.ClearData();
        if (rulChart != null) rulChart.ClearData();

        // Reset maxDegradationSeen trong ChartManager
        if (chartManager != null)
            chartManager.ResetData();

        // Reset CSV buffer
        dataList.Clear();
        dataList.Add(new string[] {
            "Thoi Gian", "Temperature", "errRPM",
            "Jitter", "Runtime", "HI", "RUL"
        });

        Debug.Log("[Chart] Đã xóa dữ liệu và reset HI/RUL!");
    }

    // ================================================================
    //  NÚT BUILD CSV
    // ================================================================
    public void BuildCSV()
    {
        StartCoroutine(FetchAndBuildCSV());
    }

    private IEnumerator FetchAndBuildCSV()
    {
        using (UnityWebRequest req = UnityWebRequest.Get($"{DeviceUrl}.json"))
        {
            req.timeout = 5;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                // Thêm snapshot hiện tại vào CSV
                try
                {
                    DeviceData d = JsonUtility.FromJson<DeviceData>(req.downloadHandler.text);
                    if (d != null)
                    {
                        dataList.Add(new string[] {
                            DateTime.Now.ToString("HH:mm:ss dd/MM/yyyy"),
                            d.temperature.ToString("F1"),
                            d.errRPM.ToString("F2"),
                            d.jitter.ToString("F3"),
                            d.runtime.ToString("F0"),
                            "--", "--"
                        });
                    }
                }
                catch { }
            }
        }

        try
        {
            string path = Application.persistentDataPath +
                "/MotorData_" +
                DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") +
                ".csv";

            using (StreamWriter sw = new StreamWriter(path, false,
                System.Text.Encoding.UTF8))
            {
                foreach (var row in dataList)
                    sw.WriteLine(string.Join(",", row));
            }

            Debug.Log($"[CSV] Đã lưu: {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CSV] Lỗi: {ex.Message}");
        }
    }

    [System.Serializable]
    private class DeviceData
    {
        public float temperature;
        public float errRPM;
        public float jitter;
        public float runtime;
    }
}