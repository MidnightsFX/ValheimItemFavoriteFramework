using UnityEngine;
using UnityEngine.UI;

#pragma warning disable IDE0130
namespace ItemFavoriteFramework {
#pragma warning restore IDE0130

    // The woven frame on one inventory cell, and the grey veil over a trash-flagged item's icon. Lives on
    // the cell's own GameObject, so it is created with the cell, dies with it when vanilla rebuilds the
    // grid, and moves with it when a mod such as EAQS relocates cells.
    //
    // A cell image that should not show has its GameObject inactive; Image.enabled is left to other mods.
    // SeneaL UI switches off the images other mods put on a cell, and when it lets go of the cell switches
    // all of them on, including those that were off before.
    internal class SlotMarker : MonoBehaviour {
        private Image outerCord;
        private Image innerCord;
        private Image icon;
        private Image veil;
        private Image markIcon;

        // Filled in by GridVisualsPatch each frame, then applied.
        internal bool SlotFavorited;
        internal ItemMark ItemMark;
        internal CustomMarkType CustomMark;

        internal static SlotMarker For(InventoryElement element) {
            SlotMarker marker = element.GetComponent<SlotMarker>();
            if (marker == null) {
                marker = element.gameObject.AddComponent<SlotMarker>();
                marker.Build(element);
            }
            return marker;
        }

        private void Build(InventoryElement element) {
            GameObject weave = new GameObject("IFF_Weave", typeof(RectTransform));
            FillParent(weave, element.transform);

            // Just above the item icon, under the amount/quality text and the equipped marker. Parented to
            // the cell root rather than a vanilla child, since UI replacers (Auga) may not have them all.
            icon = element.m_icon;
            if (icon != null && icon.transform.parent == element.transform) {
                weave.transform.SetSiblingIndex(icon.transform.GetSiblingIndex() + 1);
            } else {
                weave.transform.SetAsLastSibling();
            }
            innerCord = NewImage("IFF_WeaveInner", weave.transform, SpriteFactory.WeaveInner);
            outerCord = NewImage("IFF_WeaveOuter", weave.transform, SpriteFactory.WeaveOuter);

            // The icon's own sprite again, in translucent grey on top of it. A child of the icon so it
            // always covers exactly the icon. Tinting the icon itself would fight vanilla, which sets its
            // colour every frame, and redraw the inventory every frame a trash item is in view.
            if (icon != null) {
                veil = NewImage("IFF_TrashVeil", icon.transform, null);
                veil.preserveAspect = icon.preserveAspect;
            }

            // A custom mark's icon, in the cell's top-left corner, above the weave.
            markIcon = NewImage("IFF_MarkIcon", element.transform, null);
            RectTransform iconRect = markIcon.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0f, 1f);
            iconRect.anchoredPosition = new Vector2(2f, -2f);
            iconRect.sizeDelta = new Vector2(20f, 20f);
            iconRect.SetSiblingIndex(weave.transform.GetSiblingIndex() + 1);
            markIcon.preserveAspect = true;
        }

        // Starts out hidden, filling its parent.
        internal static Image NewImage(string name, Transform parent, Sprite sprite) {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            FillParent(go, parent);
            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            go.SetActive(false);
            return image;
        }

        private static void FillParent(GameObject go, Transform parent) {
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, worldPositionStays: false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal void Reset(bool slotFavorited) {
            SlotFavorited = slotFavorited;
            ItemMark = ItemMark.None;
            CustomMark = null;
        }

        internal void Apply() {
            if (outerCord == null) { return; }

            // The item's mark takes the inner cord and a favorited slot the outer one, so both show at once.
            // A cell with only one of them weaves both cords in its colour.
            bool marked = TryGetItemColor(out Color itemColor);
            bool woven = marked || SlotFavorited;
            if (woven) {
                Color slotColor = ValConfig.BorderColorFavoritedSlot.Value;
                innerCord.color = marked ? itemColor : slotColor;
                outerCord.color = SlotFavorited ? slotColor : itemColor;
            }
            Show(innerCord, woven);
            Show(outerCord, woven);

            Sprite markSprite = CustomMark != null ? CustomMark.Icon : null;
            if (markSprite != null) { markIcon.sprite = markSprite; }
            Show(markIcon, markSprite != null);

            if (veil != null) {
                Color veilColor = ValConfig.IconOverlayTrashFlaggedItem.Value;
                bool veiled = ItemMark == ItemMark.Trash && veilColor.a > 0f && icon.enabled;
                if (veiled) {
                    veil.sprite = icon.sprite;
                    veil.color = veilColor;
                }
                Show(veil, veiled);
            }
        }

        // Switches the image on only as it appears. A UI replacer that then hides it is left to it: fighting
        // over it would redraw the inventory every frame.
        internal static void Show(Image image, bool show) {
            if (image.gameObject.activeSelf == show) { return; }
            if (show) { image.enabled = true; }
            image.gameObject.SetActive(show);
        }

        // A custom mark outranks the built-in ones (it is about this item right now).
        private bool TryGetItemColor(out Color color) {
            if (CustomMark != null) {
                color = CustomMark.Color;
            } else if (ItemMark == ItemMark.Favorite) {
                color = ValConfig.BorderColorFavoritedItem.Value;
            } else if (ItemMark == ItemMark.Trash) {
                color = ValConfig.BorderColorTrashFlaggedItem.Value;
            } else {
                color = default;
                return false;
            }
            return true;
        }
    }
}
