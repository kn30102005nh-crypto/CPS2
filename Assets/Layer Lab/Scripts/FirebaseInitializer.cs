using System;
using UnityEngine;
using Firebase;

/// <summary>
/// Singleton khởi tạo Firebase MỘT LẦN duy nhất.
/// Gắn script này vào một GameObject rỗng tên "FirebaseInitializer" trong Scene.
/// Tất cả script khác dùng FirebaseInitializer.OnReady để chờ Firebase sẵn sàng.
/// </summary>
public class FirebaseInitializer : MonoBehaviour
{
    public static FirebaseInitializer Instance { get; private set; }

    // Các script khác đăng ký vào đây để được gọi khi Firebase sẵn sàng
    public event Action OnFirebaseReady;

    public bool IsReady { get; private set; } = false;

    private void Awake()
    {
        // Singleton pattern — chỉ tồn tại 1 instance, không bị destroy khi load scene
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
        {
            // Callback này chạy trên background thread → dùng flag để xử lý ở main thread
            if (task.IsFaulted || task.IsCanceled ||
                task.Result != DependencyStatus.Available)
            {
                Debug.LogError("[Firebase] Dependency lỗi: " +
                    (task.IsFaulted ? task.Exception?.Message : task.Result.ToString()));
                return;
            }

            // Báo hiệu cho main thread xử lý tiếp
            _dependencyResolved = true;
        });
    }

    private bool _dependencyResolved = false;

    private void Update()
    {
        if (!_dependencyResolved) return;
        _dependencyResolved = false;

        IsReady = true;
        Debug.Log("[Firebase] ✅ Sẵn sàng!");

        // Gọi tất cả listener đã đăng ký
        OnFirebaseReady?.Invoke();
    }
}
