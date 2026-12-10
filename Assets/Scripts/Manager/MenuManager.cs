using System.Collections.Generic;
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [System.Serializable]
    public class PanelEntry
    {
        public string id;
        public GameObject panel;
    }

    [Header("Daftar Panel (id harus unik, huruf kecil semua)")]
    [SerializeField] private PanelEntry[] panels;

    [Header("Perilaku")]
    [Tooltip("Panel yang aktif saat scene mulai (kosong = semua mati)")]
    [SerializeField] private string startPanelId = "menu";
    [Tooltip("Tombol ESC = kembali ke panel sebelumnya")]
    [SerializeField] private bool escAsBack = true;
    
    [Tooltip("Matikan di MainMenu: panel home baru muncul setelah pan kamera selesai")]
    [SerializeField] private bool showStartPanelOnAwake = true;

    // Hook untuk fase polishing: transisi/fade tanpa mengubah script ini
    public event System.Action<string, bool> OnPanelChanged;

    private readonly Stack<string> _history = new Stack<string>();
    private string _currentId = "";

    public string CurrentPanelId => _currentId;

    private void Awake()
    {
        foreach (var p in panels)
            if (p.panel != null) p.panel.SetActive(false);

        if (showStartPanelOnAwake && !string.IsNullOrEmpty(startPanelId))
            ShowExclusive(startPanelId, false);
    }

    private void Update()
    {
        if (escAsBack && Input.GetKeyDown(KeyCode.Escape) && _history.Count > 0)
            Back();
    }

    // ===== API UNTUK TOMBOL (pilih via dropdown onClick di Inspector) =====
    public void Open(string id) => SetPanel(id, true);
    public void Close(string id) => SetPanel(id, false);
    public void Toggle(string id) => SetPanel(id, !IsOpen(id));
    public void OpenExclusive(string id) => ShowExclusive(id, true);

    public void Back()
    {
        if (_history.Count == 0) return;
        string prev = _history.Pop();
        ShowExclusive(prev, false);
    }

    public bool IsOpen(string id)
    {
        var p = Find(id);
        return p != null && p.panel != null && p.panel.activeSelf;
    }

    // ===== INTERNAL =====
    private void ShowExclusive(string id, bool pushHistory)
    {
        if (pushHistory && !string.IsNullOrEmpty(_currentId) && _currentId != id)
            _history.Push(_currentId);

        foreach (var p in panels)
        {
            if (p.panel == null) continue;
            bool shouldOpen = (p.id == id);
            if (p.panel.activeSelf != shouldOpen)
            {
                p.panel.SetActive(shouldOpen);
                OnPanelChanged?.Invoke(p.id, shouldOpen);
            }
        }
        _currentId = id;
    }

    private void SetPanel(string id, bool show)
    {
        var p = Find(id);
        if (p == null || p.panel == null)
        {
            Debug.LogWarning($"[MenuManager] Panel id '{id}' tidak ditemukan di daftar.");
            return;
        }
        if (p.panel.activeSelf != show)
        {
            p.panel.SetActive(show);
            OnPanelChanged?.Invoke(id, show);
        }
    }

    private PanelEntry Find(string id)
    {
        foreach (var p in panels)
            if (p.id == id) return p;
        return null;
    }
}