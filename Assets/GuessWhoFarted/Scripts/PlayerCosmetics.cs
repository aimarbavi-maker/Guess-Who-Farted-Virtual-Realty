using System;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>What the player picked in the locker. Saved on the headset, so it stays between games.</summary>
    public static class Locker
    {
        public enum Slot { Hat, Glasses, Backpack, Fur }
        public static event Action Changed;

        static string Key(Slot slot) => "locker_" + slot;

        public static int Get(Slot slot) => PlayerPrefs.GetInt(Key(slot), slot == Slot.Backpack ? 1 : 0);

        public static void Set(Slot slot, int index)
        {
            PlayerPrefs.SetInt(Key(slot), index);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Hats, glasses and backpacks for the player's gorilla (models from Poly Pizza, see CREDITS.txt).
    /// Index 0 of each slot is "none"; item i is shown when the locker picks i + 1.
    /// </summary>
    public class PlayerCosmetics : MonoBehaviour
    {
        [Serializable]
        public class Item
        {
            public string name;
            public GameObject model;
        }

        public Item[] hats = new Item[0];
        public Item[] glasses = new Item[0];
        public Item[] backpacks = new Item[0];

        [Header("Fur colour")]
        [Tooltip("Body and head meshes of the gorilla.")]
        public Renderer[] furRenderers = new Renderer[0];
        [Tooltip("Which material slot of those meshes is the fur.")]
        public int furMaterialIndex;
        public static readonly string[] FurNames = { "Default", "Brown", "Red", "Blue", "Green", "Pink", "Purple", "Orange", "White", "Gold" };
        public static readonly Color[] FurColors =
        {
            Color.clear, new Color(0.35f, 0.2f, 0.1f), new Color(0.6f, 0.08f, 0.06f), new Color(0.1f, 0.25f, 0.65f), new Color(0.12f, 0.5f, 0.15f),
            new Color(0.9f, 0.4f, 0.6f), new Color(0.4f, 0.15f, 0.6f), new Color(0.9f, 0.45f, 0.08f), new Color(0.85f, 0.85f, 0.82f), new Color(0.85f, 0.65f, 0.15f),
        };
        MaterialPropertyBlock block;

        public Item[] ItemsFor(Locker.Slot slot) => slot == Locker.Slot.Hat ? hats : slot == Locker.Slot.Glasses ? glasses : backpacks;

        public string NameFor(Locker.Slot slot)
        {
            int i = Locker.Get(slot);
            if (slot == Locker.Slot.Fur) return FurNames[Mathf.Clamp(i, 0, FurNames.Length - 1)];
            var items = ItemsFor(slot);
            return i <= 0 || i > items.Length ? "None" : items[i - 1].name;
        }

        public void Next(Locker.Slot slot)
        {
            int count = slot == Locker.Slot.Fur ? FurNames.Length : ItemsFor(slot).Length + 1;
            Locker.Set(slot, (Locker.Get(slot) + 1) % count);
        }

        void OnEnable()
        {
            Locker.Changed += Apply;
            Apply();
        }

        void OnDisable() => Locker.Changed -= Apply;

        void Apply()
        {
            Show(hats, Locker.Get(Locker.Slot.Hat));
            Show(glasses, Locker.Get(Locker.Slot.Glasses));
            Show(backpacks, Locker.Get(Locker.Slot.Backpack));
            ApplyFur(Locker.Get(Locker.Slot.Fur));
        }

        void ApplyFur(int index)
        {
            if (block == null) block = new MaterialPropertyBlock();
            index = Mathf.Clamp(index, 0, FurColors.Length - 1);
            foreach (var r in furRenderers)
            {
                if (r == null) continue;
                if (index == 0) { r.SetPropertyBlock(null, furMaterialIndex); continue; }
                r.GetPropertyBlock(block, furMaterialIndex);
                block.SetColor("_BaseColor", FurColors[index]);
                r.SetPropertyBlock(block, furMaterialIndex);
            }
        }

        static void Show(Item[] items, int picked)
        {
            for (int i = 0; i < items.Length; i++)
                if (items[i].model != null) items[i].model.SetActive(i + 1 == picked);
        }
    }
}
