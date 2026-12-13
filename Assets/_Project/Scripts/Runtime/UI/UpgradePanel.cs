using System.Collections.Generic;
using System.Text;
using NexusEternal.Core.Economy;
using NexusEternal.Core.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace NexusEternal.UI
{
    /// <summary>Gemi atölyesi: kaynak harcayarak kalıcı yükseltmeler.</summary>
    public sealed class UpgradePanel : MonoBehaviour
    {
        private sealed class Row
        {
            public UpgradeId Id;
            public Text Title;
            public Text Desc;
            public Text Cost;
            public Button Buy;
            public Text BuyLabel;
        }

        private GameManager _gm;
        private readonly List<Row> _rows = new List<Row>();
        private readonly StringBuilder _sb = new StringBuilder();

        public bool IsOpen => gameObject.activeSelf;

        public static UpgradePanel Create(RectTransform modalLayer, GameManager gm)
        {
            var dim = UIFactory.Stretch("UpgradePanel", modalLayer);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0.01f, 0.05f, 0.72f);
            var panel = dim.gameObject.AddComponent<UpgradePanel>();
            panel._gm = gm;

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 940f));
            UIFactory.Panel(box, Palette.PanelLight);

            var title = UIFactory.Rect("Title", box, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(0f, 70f));
            UIFactory.Label(title, "GEMİ ATÖLYESİ", 44, Palette.NeonCyan, TextAnchor.MiddleCenter, FontStyle.Bold);

            var close = UIFactory.Rect("Close", box, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(90f, 80f));
            UIFactory.MakeButton(close, "X", 38, new Color(0.5f, 0.12f, 0.18f), panel.Hide);

            float y = -110f;
            foreach (var def in gm.Session.Upgrades.Definitions)
            {
                panel._rows.Add(panel.CreateRow(box, def, y));
                y -= 160f;
            }
            dim.gameObject.SetActive(false);
            return panel;
        }

        private Row CreateRow(RectTransform box, UpgradeDefinition def, float y)
        {
            var r = UIFactory.Rect(def.id.ToString(), box, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(-60f, 148f));
            UIFactory.Panel(r, Palette.PanelDark, outline: false, raycast: false);

            var title = UIFactory.Rect("Title", r, new Vector2(0f, 1f), new Vector2(0.62f, 1f), new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(0f, 50f));
            var desc = UIFactory.Rect("Desc", r, new Vector2(0f, 1f), new Vector2(0.62f, 1f), new Vector2(0f, 1f), new Vector2(24f, -60f), new Vector2(0f, 36f));
            var cost = UIFactory.Rect("Cost", r, new Vector2(0f, 0f), new Vector2(0.72f, 0f), new Vector2(0f, 0f), new Vector2(24f, 10f), new Vector2(0f, 44f));
            var buy = UIFactory.Rect("Buy", r, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(300f, 110f));

            var row = new Row
            {
                Id = def.id,
                Title = UIFactory.Label(title, def.displayName, 34, Palette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold),
                Desc = UIFactory.Label(desc, def.description, 24, Palette.TextDim, TextAnchor.MiddleLeft),
                Cost = UIFactory.Label(cost, "", 26, Palette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold),
            };
            var id = def.id;
            row.Buy = UIFactory.MakeButton(buy, "YÜKSELT", 32, new Color(0.15f, 0.5f, 0.35f), () => Purchase(id));
            row.BuyLabel = row.Buy.GetComponentInChildren<Text>();
            return row;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        private void Purchase(UpgradeId id)
        {
            var s = _gm.Session;
            if (s.Upgrades.TryPurchase(id, s.Bank))
            {
                var def = s.Upgrades.GetDefinition(id);
                GameEvents.RaiseToast($"{def.displayName} → Seviye {s.Upgrades.GetLevel(id)}", Palette.Good);
                _gm.SaveNow();
            }
            else
            {
                GameEvents.RaiseToast("Yeterli kaynak yok", Palette.Danger);
            }
            Refresh();
        }

        public void Refresh()
        {
            var s = _gm.Session;
            foreach (var row in _rows)
            {
                var def = s.Upgrades.GetDefinition(row.Id);
                int lvl = s.Upgrades.GetLevel(row.Id);
                row.Title.text = $"{def.displayName}  <color=#33E6FF>Sv {lvl}/{def.maxLevel}</color>";
                if (s.Upgrades.IsMaxed(row.Id))
                {
                    row.Cost.text = "<color=#66FF88>MAKSİMUM</color>";
                    row.Buy.interactable = false;
                    row.BuyLabel.text = "TAMAM";
                    continue;
                }
                _sb.Clear();
                _sb.Append("Bedel: ");
                var cost = s.Upgrades.GetCost(row.Id);
                for (int i = 0; i < cost.Length; i++)
                {
                    bool enough = s.Bank.Get(cost[i].type) >= cost[i].amount;
                    _sb.Append(enough ? "<color=#E6F2FF>" : "<color=#FF4D59>")
                       .Append(Hud.Format(cost[i].amount)).Append(' ').Append(ResourceTypes.DisplayName(cost[i].type))
                       .Append("</color>");
                    if (i < cost.Length - 1) _sb.Append("  •  ");
                }
                row.Cost.text = _sb.ToString();
                row.Buy.interactable = s.Bank.CanAfford(cost);
                row.BuyLabel.text = "YÜKSELT";
            }
        }
    }
}
