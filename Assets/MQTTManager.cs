using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class MQTTManager : MonoBehaviour
{
    [Header("Firebase Config")]
    public string firebaseUrl = "https://cpsv20-c4744-default-rtdb.firebaseio.com";
    public string devicePath  = "devices/esp32_1";

    [Header("Motor Model")]
    public Transform fanObject;

    [Header("Motor Settings")]
    public float speedStep = 10f;
    public float maxRPM    = 300f;

    private float targetRPM  = 0f;
    private float displayRPM = 0f;
    private bool  isRunning  = false;
    private bool  isPendingPut = false;

    private float lastStartTime  = -999f;
    private float lastStopTime   = -999f;
    private float lastSpeedUpTime= -999f;
    private float lastSpeedDnTime= -999f;
    private const float DEBOUNCE = 0.3f;

    private string DeviceUrl => $"{firebaseUrl}/{devicePath}";

    // ================================================================
    //  START — đọc toàn bộ state từ Firebase, không ghi gì
    // ================================================================
    private void Start()
    {
        StartCoroutine(InitFromFirebase());
    }

    private IEnumerator InitFromFirebase()
    {
        Debug.Log("[MQTT] Đang đồng bộ từ Firebase...");

        using (UnityWebRequest req = UnityWebRequest.Get($"{DeviceUrl}.json"))
        {
            req.timeout = 5;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    DeviceSnapshot snap = JsonUtility.FromJson<DeviceSnapshot>(req.downloadHandler.text);
                    if (snap != null)
                    {
                        targetRPM  = snap.targetRPM;
                        displayRPM = snap.rpm;
                        isRunning  = (snap.state == "Active");

                        Debug.Log($"[MQTT] Sync OK: state={snap.state} targetRPM={targetRPM} rpm={snap.rpm}");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[MQTT] Parse lỗi: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"[MQTT] Không đọc được Firebase: {req.error}");
            }
        }

        // Bắt đầu poll sau khi đã sync xong
        StartCoroutine(PollFirebaseState());
        StartCoroutine(PollActualRPM());
    }

    // ================================================================
    //  POLL STATE + targetRPM — đồng bộ liên tục từ phần cứng
    // ================================================================
    private IEnumerator PollFirebaseState()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);
            if (isPendingPut) continue; // Đang PUT → bỏ qua poll tránh conflict

            using (UnityWebRequest req = UnityWebRequest.Get($"{DeviceUrl}.json"))
            {
                req.timeout = 5;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        DeviceSnapshot snap = JsonUtility.FromJson<DeviceSnapshot>(req.downloadHandler.text);
                        if (snap != null)
                        {
                            targetRPM = snap.targetRPM;
                            isRunning = (snap.state == "Active") || snap.rpm > 5f;
                        }
                    }
                    catch { }
                }
            }
        }
    }

    // ================================================================
    //  POLL RPM thực tế — quay model 3D
    // ================================================================
    private IEnumerator PollActualRPM()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);

            using (UnityWebRequest req = UnityWebRequest.Get($"{DeviceUrl}/rpm.json"))
            {
                req.timeout = 5;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    string text = req.downloadHandler.text.Trim().Trim('"');
                    if (float.TryParse(text, out float rpm))
                        displayRPM = rpm;
                }
            }
        }
    }

    // ================================================================
    //  UPDATE — quay model
    // ================================================================
    private void Update()
    {
        if (fanObject == null) return;
        if (displayRPM < 1f) return;

        float degreesPerSecond = displayRPM * 360f / 60f;
        fanObject.Rotate(Vector3.forward, degreesPerSecond * Time.deltaTime, Space.Self);
    }

    // ================================================================
    //  PUT Firebase
    // ================================================================
    private IEnumerator PutValue(string field, string jsonValue)
    {
        isPendingPut = true;

        using (UnityWebRequest req = new UnityWebRequest($"{DeviceUrl}/{field}.json", "PUT"))
        {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(jsonValue);
            req.uploadHandler   = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 5;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
                Debug.LogWarning($"[MQTT] PUT {field} lỗi: {req.error}");
        }

        yield return new WaitForSeconds(0.3f);
        isPendingPut = false;
    }

    // ================================================================
    //  BUTTONS — không reset state, chỉ ghi đúng thứ cần thiết
    // ================================================================
    public void OnStartButton()
    {
        if (Time.time - lastStartTime < DEBOUNCE) return;
        lastStartTime = Time.time;

        isRunning = true;
        if (targetRPM <= 0f) targetRPM = 10f;

        StartCoroutine(PutValue("state", "\"Active\""));
        StartCoroutine(PutValue("targetRPM", ((int)targetRPM).ToString()));
        Debug.Log($"[MQTT] START → targetRPM={targetRPM}");
    }

    public void OnStopButton()
    {
        if (Time.time - lastStopTime < DEBOUNCE) return;
        lastStopTime = Time.time;

        isRunning  = false;
        displayRPM = 0f;

        // Chỉ ghi state, KHÔNG reset targetRPM
        StartCoroutine(PutValue("state", "\"Inactive\""));
        Debug.Log("[MQTT] STOP");
    }

    public void OnSpeedUpButton()
    {
        if (Time.time - lastSpeedUpTime < DEBOUNCE) return;
        lastSpeedUpTime = Time.time;

        targetRPM = Mathf.Clamp(targetRPM + speedStep, 0f, maxRPM);
        StartCoroutine(PutValue("targetRPM", ((int)targetRPM).ToString()));
        Debug.Log($"[MQTT] RPM Up → {targetRPM}");
    }

    public void OnSpeedDownButton()
    {
        if (Time.time - lastSpeedDnTime < DEBOUNCE) return;
        lastSpeedDnTime = Time.time;

        targetRPM = Mathf.Clamp(targetRPM - speedStep, 0f, maxRPM);
        StartCoroutine(PutValue("targetRPM", ((int)targetRPM).ToString()));
        Debug.Log($"[MQTT] RPM Down → {targetRPM}");
    }

    // ================================================================
    //  DATA MODEL
    // ================================================================
    [System.Serializable]
    private class DeviceSnapshot
    {
        public float  targetRPM;
        public float  rpm;
        public string state;
        public string motorState;
    }
}