using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoLoa
{
    /// <summary>
    /// Điều khiển xây dựng: chọn loại trụ (phím 1-4 hoặc nút), di chuột để xem trước vị trí + tầm bắn,
    /// click trái để xây; click vào trụ có sẵn để chọn (nâng cấp U / bán X); chuột phải / Esc để huỷ.
    /// </summary>
    public class BuildController : MonoBehaviour
    {
        public TowerData Placing { get; private set; }
        public Tower Selected { get; private set; }
        public event Action SelectionChanged;

        LevelSession session;
        Transform cursor;
        GameObject cursorFill;
        GameObject rangeRing;
        GameObject ghost;
        TowerData ghostData;
        Vector2Int hoverCell = new(-999, -999);
        bool hoverValid;

        static readonly Color Ok = Palette.Good;
        static readonly Color Bad = Palette.Danger;

        public void Init(LevelSession s)
        {
            session = s;
            cursor = new GameObject("BuildCursor").transform;
            cursor.SetParent(transform, false);
            cursorFill = ModelFactory.Part(cursor, Shape.Cube, new Vector3(0, 0.1f, 0), new Vector3(GridMap.TileSize * 0.96f, 0.04f, GridMap.TileSize * 0.96f), Vector3.zero, Mats.Unlit(Palette.WithAlpha(Ok, 0.35f)), "Fill");
            cursor.gameObject.SetActive(false);
            rangeRing = ModelFactory.RangeRing(transform, Palette.Cream);
            rangeRing.SetActive(false);
        }

        public void BeginPlacing(TowerData data)
        {
            if (data == null) return;
            if (!session.CanAfford(data.cost))
            {
                AudioManager.PlayStatic(Sfx.Error, 0.6f);
                return;
            }
            Deselect();
            Placing = data;
            AudioManager.PlayStatic(Sfx.Click, 0.6f);
            SelectionChanged?.Invoke();
        }

        public void Cancel()
        {
            Placing = null;
            DestroyGhost();
            Deselect();
            SelectionChanged?.Invoke();
        }

        public void Select(Tower t)
        {
            Placing = null;
            DestroyGhost();
            Selected = t;
            AudioManager.PlayStatic(Sfx.Click, 0.6f);
            SelectionChanged?.Invoke();
        }

        void Deselect()
        {
            if (Selected == null) return;
            Selected = null;
            SelectionChanged?.Invoke();
        }

        public void UpgradeSelected()
        {
            if (Selected == null) return;
            if (!session.UpgradeTower(Selected)) AudioManager.PlayStatic(Sfx.Error, 0.6f);
            SelectionChanged?.Invoke();
        }

        public void SellSelected()
        {
            if (Selected == null) return;
            session.SellTower(Selected);
            Selected = null;
            SelectionChanged?.Invoke();
        }

        void Update()
        {
            if (session == null || !session.IsRunning)
            {
                cursor.gameObject.SetActive(false);
                rangeRing.SetActive(false);
                if (ghost) ghost.SetActive(false);
                return;
            }
            HandleKeys();
            HandlePointer();
            UpdateVisuals();
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var towers = GameContent.Towers;
            if (kb.digit1Key.wasPressedThisFrame && towers.Count > 0) BeginPlacing(towers[0]);
            if (kb.digit2Key.wasPressedThisFrame && towers.Count > 1) BeginPlacing(towers[1]);
            if (kb.digit3Key.wasPressedThisFrame && towers.Count > 2) BeginPlacing(towers[2]);
            if (kb.digit4Key.wasPressedThisFrame && towers.Count > 3) BeginPlacing(towers[3]);
            if (Selected != null)
            {
                if (kb.uKey.wasPressedThisFrame) UpgradeSelected();
                if (kb.xKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame) SellSelected();
            }
        }

        void HandlePointer()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            bool overUI = UIFactory.PointerOverUI();
            hoverValid = false;
            if (!overUI && CameraRig.Instance && CameraRig.Instance.ScreenToGround(mouse.position.ReadValue(), out var world))
            {
                hoverCell = session.Map.ToCell(world);
                hoverValid = session.Map.InBounds(hoverCell);
            }

            if (mouse.rightButton.wasReleasedThisFrame && mouse.delta.ReadValue().sqrMagnitude < 4f && Placing != null)
                Cancel();

            if (!mouse.leftButton.wasPressedThisFrame || overUI) return;

            if (Placing != null)
            {
                if (hoverValid && session.CanBuildAt(hoverCell))
                {
                    var built = session.BuildTower(Placing, hoverCell);
                    if (built == null) AudioManager.PlayStatic(Sfx.Error, 0.6f);
                    // Giữ Shift để xây liên tiếp, nếu không thì chọn luôn trụ vừa xây
                    var kb = Keyboard.current;
                    bool keep = kb != null && kb.shiftKey.isPressed && built != null && session.CanAfford(Placing.cost);
                    if (!keep && built != null) { Placing = null; DestroyGhost(); SelectionChanged?.Invoke(); }
                }
                else AudioManager.PlayStatic(Sfx.Error, 0.5f);
                return;
            }

            var tower = hoverValid ? session.Map.TowerAt(hoverCell) : null;
            if (tower != null) Select(tower);
            else if (Selected != null) { Selected = null; SelectionChanged?.Invoke(); }
        }

        void UpdateVisuals()
        {
            // Ô con trỏ: xanh = xây được, đỏ = không
            bool showCursor = hoverValid && (Placing != null || session.Map.TowerAt(hoverCell) != null || session.CanBuildAt(hoverCell));
            cursor.gameObject.SetActive(showCursor);
            if (showCursor)
            {
                cursor.position = session.Map.ToWorld(hoverCell);
                bool ok = Placing == null || (session.CanBuildAt(hoverCell) && session.CanAfford(Placing.cost));
                cursorFill.GetComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(Palette.WithAlpha(ok ? (Placing == null ? Palette.Cream : Ok) : Bad, 0.35f));
            }

            // Bóng trụ xem trước
            if (Placing != null && hoverValid)
            {
                if (ghost == null || ghostData != Placing)
                {
                    DestroyGhost();
                    ghost = ModelFactory.Tower(Placing.kind, 1, transform);
                    ghostData = Placing;
                    foreach (var r in ghost.GetComponentsInChildren<MeshRenderer>())
                        r.sharedMaterial = Mats.Unlit(Palette.WithAlpha(Palette.Cream, 0.45f));
                }
                ghost.SetActive(true);
                ghost.transform.position = session.Map.ToWorld(hoverCell) + Vector3.up * 0.06f;
                ShowRange(ghost.transform.position, Placing.levels[0].range, session.CanBuildAt(hoverCell) ? Palette.Cream : Bad);
            }
            else if (Selected != null)
            {
                if (ghost) ghost.SetActive(false);
                ShowRange(Selected.transform.position, Selected.Stats.range, Palette.Gold);
            }
            else
            {
                if (ghost) ghost.SetActive(false);
                rangeRing.SetActive(false);
            }
        }

        void ShowRange(Vector3 pos, float range, Color c)
        {
            rangeRing.SetActive(true);
            rangeRing.transform.position = new Vector3(pos.x, 0.12f, pos.z);
            rangeRing.transform.localScale = new Vector3(range, 1, range);
            rangeRing.transform.Find("Edge").GetComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(Palette.WithAlpha(c, 0.7f));
            rangeRing.transform.Find("Fill").GetComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(Palette.WithAlpha(c, 0.12f));
        }

        void DestroyGhost()
        {
            if (ghost) Destroy(ghost);
            ghost = null;
            ghostData = null;
        }
    }
}
