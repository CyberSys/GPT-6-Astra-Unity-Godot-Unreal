using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Astra
{
    [Serializable]
    public class ItemStack
    {
        public string id;
        public int count, durability, enchant;
        public bool Empty => string.IsNullOrEmpty(id) || count <= 0;
        public ItemStack() { id = ""; }
        public ItemStack(string id, int count = 1)
        {
            this.id = id; this.count = count;
            durability = Catalog.Item(id)?.Durability ?? 0;
        }
        public ItemStack Clone() => new ItemStack { id = id, count = count, durability = durability, enchant = enchant };
        public void Clear() { id = ""; count = durability = enchant = 0; }
    }

    [Serializable]
    public class Inventory
    {
        public ItemStack[] Slots;
        public Inventory(int size = 36) { Slots = new ItemStack[size]; Normalize(); }
        public void Normalize()
        {
            if (Slots == null) Slots = new ItemStack[36];
            for (int i = 0; i < Slots.Length; i++) if (Slots[i] == null) Slots[i] = new ItemStack();
        }
        public int Count(string id) => Slots.Where(s => s != null && !s.Empty && CraftingLogic.Matches(id, s.id)).Sum(s => s.count);
        public bool Remove(string id, int count)
        {
            if (Count(id) < count) return false;
            for (int i = 0; i < Slots.Length && count > 0; i++)
            {
                var s = Slots[i];
                if (s.Empty || !CraftingLogic.Matches(id, s.id)) continue;
                int take = Math.Min(count, s.count); s.count -= take; count -= take;
                if (s.count == 0) s.Clear();
            }
            return true;
        }
        public int Add(string id, int count) => Add(new ItemStack(id, count));
        public int Add(ItemStack stack)
        {
            if (stack == null || stack.Empty || Catalog.Item(stack.id) == null) return stack?.count ?? 0;
            int left = stack.count, max = Math.Max(1, Catalog.Item(stack.id).MaxStack);
            foreach (var s in Slots)
            {
                if (s.Empty || s.id != stack.id || s.durability != stack.durability || s.enchant != stack.enchant) continue;
                int n = Math.Min(left, Math.Max(0, max - s.count)); s.count += n; left -= n;
                if (left == 0) return 0;
            }
            for (int i = 0; i < Slots.Length && left > 0; i++) if (Slots[i].Empty)
            {
                Slots[i] = stack.Clone(); Slots[i].count = Math.Min(left, max); left -= Slots[i].count;
            }
            return left;
        }
        public void Clear() { foreach (var s in Slots) s.Clear(); }
    }

    public static class CraftingLogic
    {
        public static bool Matches(string ingredient, string item)
        {
            if (string.IsNullOrEmpty(ingredient) || ingredient == "." || ingredient == "_") return string.IsNullOrEmpty(item);
            if (!ingredient.StartsWith("#")) return ingredient == item;
            if (string.IsNullOrEmpty(item)) return false;
            switch (ingredient)
            {
                case "#planks": return item.EndsWith("_planks");
                case "#logs": return item.EndsWith("_log") || item.EndsWith("_stem") || item == "bamboo_block";
                case "#wool": return item.EndsWith("_wool") || item == "wool";
                case "#stone": return item == "cobblestone" || item == "cobbled_deepslate" || item == "blackstone";
                case "#coal": return item == "coal" || item == "charcoal";
                case "#sand": return item == "sand" || item == "red_sand";
                default: return item == ingredient.Substring(1);
            }
        }
        public static List<string> Ingredients(RecipeDef recipe)
        {
            if (recipe.Shapeless || recipe.Pattern == null || recipe.Pattern.Length == 0)
                return (recipe.Ingredients ?? Array.Empty<string>()).Where(s => s != "." && s != "_" && !string.IsNullOrEmpty(s)).ToList();
            return recipe.Pattern.SelectMany(s => s.Split(' ')).Where(s => s != "." && s != "_" && !string.IsNullOrEmpty(s)).ToList();
        }
        public static bool CanCraft(RecipeDef recipe, Inventory inv)
        {
            var scratch = new Inventory(inv.Slots.Length);
            scratch.Slots = inv.Slots.Select(s => s.Clone()).ToArray();
            foreach (var ingredient in Ingredients(recipe)) if (!scratch.Remove(ingredient, 1)) return false;
            return scratch.Add(recipe.Output, recipe.Count) == 0;
        }
        public static bool Craft(RecipeDef recipe, Inventory inv)
        {
            if (!CanCraft(recipe, inv)) return false;
            foreach (string s in Ingredients(recipe)) inv.Remove(s, 1);
            inv.Add(recipe.Output, recipe.Count); return true;
        }
        public static RecipeDef MatchGrid(ItemStack[] grid, int width)
        {
            var occupied = new List<int>();
            for (int i = 0; i < width * width; i++) if (grid[i] != null && !grid[i].Empty) occupied.Add(i);
            if (occupied.Count == 0) return null;
            foreach (var r in Catalog.Recipes)
            {
                if (!string.IsNullOrEmpty(r.Station) && r.Station != "crafting") continue;
                var ingredients = Ingredients(r);
                if (ingredients.Count != occupied.Count) continue;
                if (r.Shapeless)
                {
                    var left = occupied.Select(i => grid[i].id).ToList(); bool valid = true;
                    foreach (var s in ingredients)
                    {
                        int j = left.FindIndex(x => Matches(s, x));
                        if (j < 0) { valid = false; break; } left.RemoveAt(j);
                    }
                    if (valid) return r;
                }
                else if (r.Pattern != null && r.Pattern.Length > 0)
                {
                    var rows = r.Pattern.Select(s => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)).ToArray();
                    int rw = rows.Max(row => row.Length), rh = rows.Length;
                    for (int sy = 0; sy <= width - rh; sy++) for (int sx = 0; sx <= width - rw; sx++) for (int mirror = 0; mirror < 2; mirror++)
                    {
                        bool valid = true;
                        for (int y = 0; y < width && valid; y++) for (int x = 0; x < width; x++)
                        {
                            int rx = x - sx, ry = y - sy; string need = "";
                            if (rx >= 0 && rx < rw && ry >= 0 && ry < rh)
                            { if (mirror == 1) rx = rw - 1 - rx; if (rx < rows[ry].Length) need = rows[ry][rx]; }
                            var stack = grid[y * width + x];
                            if (!Matches(need, stack == null || stack.Empty ? "" : stack.id)) { valid = false; break; }
                        }
                        if (valid) return r;
                    }
                }
            }
            return null;
        }
    }
}
