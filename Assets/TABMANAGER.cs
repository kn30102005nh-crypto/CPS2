using UnityEngine;

public class TabManager : MonoBehaviour
{
    [Header("Các Panel")]
    public GameObject dashboardPanel;
    public GameObject chartPanel;
    public GameObject realtimePanel;
    public GameObject infoPanel;

    void Start()
    {
        // Ẩn hết trước
        if (chartPanel != null) chartPanel.SetActive(false);
        if (realtimePanel != null) realtimePanel.SetActive(false);
        
        // Hiện Dashboard và Info
        if (dashboardPanel != null) dashboardPanel.SetActive(true);
        if (infoPanel != null) infoPanel.SetActive(true);
    }

    public void ShowDashboard()
    {
        if (dashboardPanel != null) dashboardPanel.SetActive(true);
        if (chartPanel != null) chartPanel.SetActive(false);
        if (realtimePanel != null) realtimePanel.SetActive(false);
        if (infoPanel != null) infoPanel.SetActive(true);
    }

    public void ShowChart()
    {
        if (dashboardPanel != null) dashboardPanel.SetActive(false);
        if (chartPanel != null) chartPanel.SetActive(true);
        if (realtimePanel != null) realtimePanel.SetActive(false);
        if (infoPanel != null) infoPanel.SetActive(false);
    }

    public void ShowRealtime()
    {
        if (dashboardPanel != null) dashboardPanel.SetActive(false);
        if (chartPanel != null) chartPanel.SetActive(false);
        if (realtimePanel != null) realtimePanel.SetActive(true);
        if (infoPanel != null) infoPanel.SetActive(false);
    }
}