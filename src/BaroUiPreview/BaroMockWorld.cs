using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.CompilerServices;
using Barotrauma;
using Barotrauma.Items.Components;

namespace BaroUiPreview
{
    /// <summary>
    /// Helper factory for building lightweight offline Entity / Submarine / Item / Powered shells
    /// registered in Entity.dictionary so UI code calling Entity.FindEntityByID works cleanly.
    /// </summary>
    public static class BaroMockWorld
    {
        public static Submarine CreateSubmarineShell(ushort subId, string subName = "Mock Submarine")
        {
            var sub = (Submarine)RuntimeHelpers.GetUninitializedObject(typeof(Submarine));
            SetField(sub, "ID", subId);
            var info = (SubmarineInfo)RuntimeHelpers.GetUninitializedObject(typeof(SubmarineInfo));
            SetField(info, "Name", subName);
            SetProperty(sub, "Info", info);
            return sub;
        }

        public static Item RegisterMockItem(ushort id, string prefabId, Submarine? sub = null, string? roomName = null)
        {
            var item = (Item)RuntimeHelpers.GetUninitializedObject(typeof(Item));
            SetField(item, "ID", id);
            if (sub != null)
            {
                SetProperty(item, "Submarine", sub);
            }

            var tagSet = new HashSet<Identifier>();
            if (ItemPrefab.Prefabs.TryGet(new Identifier(prefabId), out var prefab) && prefab != null)
            {
                SetField(item, "Prefab", prefab);
                if (prefab.Tags != null)
                {
                    foreach (var t in prefab.Tags)
                    {
                        tagSet.Add(t);
                    }
                }
            }
            else
            {
                var dummyPrefab = (ItemPrefab)RuntimeHelpers.GetUninitializedObject(typeof(ItemPrefab));
                SetProperty(dummyPrefab, "Identifier", new Identifier(prefabId));
                SetProperty(dummyPrefab, "Tags", ImmutableHashSet<Identifier>.Empty);
                SetProperty(dummyPrefab, "Name", (LocalizedString)prefabId);
                SetField(item, "Prefab", dummyPrefab);
            }
            SetField(item, "tags", tagSet);

            if (!string.IsNullOrWhiteSpace(roomName))
            {
                var hull = (Hull)RuntimeHelpers.GetUninitializedObject(typeof(Hull));
                SetProperty(hull, "DisplayName", (LocalizedString)roomName);
                SetProperty(item, "CurrentHull", hull);
            }

            SetField(item, "components", new List<ItemComponent>());
            SetField(item, "activeComponents", new List<ItemComponent>());
            SetField(item, "componentsByType", new Dictionary<Type, List<ItemComponent>>());

            var dict = GetStaticField<Dictionary<ushort, Entity>>(typeof(Entity), "dictionary");
            if (dict != null)
            {
                dict[id] = item;
            }
            return item;
        }

        public static void AttachComponentToItem(Item item, ItemComponent comp)
        {
            SetField(comp, "item", item);
            var comps = GetField<List<ItemComponent>>(item, "components");
            comps?.Add(comp);

            var byType = GetField<Dictionary<Type, List<ItemComponent>>>(item, "componentsByType");
            if (byType != null)
            {
                Type compType = comp.GetType();
                if (!byType.TryGetValue(compType, out var list))
                {
                    list = new List<ItemComponent>();
                    byType[compType] = list;
                }
                list.Add(comp);
            }
        }

        public static Powered AttachMockPowered(Item item, float watts, bool wiredToGrid = false, float minVoltage = 0.5f)
        {
            var powered = (Powered)RuntimeHelpers.GetUninitializedObject(typeof(Powered));
            var conn = (Connection)RuntimeHelpers.GetUninitializedObject(typeof(Connection));
            SetField(conn, "Name", "power_in");
            SetField(conn, "IsOutput", false);
            SetField(conn, "item", item);
            SetField(conn, "recipients", new List<Connection>());
            SetField(conn, "recipientsDirty", false);
            SetField(conn, "wires", new HashSet<Wire>());
            SetProperty(conn, "IsPower", true);

            if (wiredToGrid)
            {
                SetField(conn, "Grid", RuntimeHelpers.GetUninitializedObject(typeof(GridInfo)));
            }

            SetField(powered, "powerIn", conn);
            SetField(powered, "powerConsumption", watts);
            SetField(powered, "currPowerConsumption", watts);
            SetProperty(powered, "MinVoltage", minVoltage);
            AttachComponentToItem(item, powered);
            return powered;
        }

        public static T? GetField<T>(object target, string name) where T : class
        {
            for (Type? t = target.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) { return f.GetValue(target) as T; }
            }
            return null;
        }

        public static T? GetStaticField<T>(Type type, string name) where T : class
        {
            var f = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return f?.GetValue(null) as T;
        }

        public static void SetStaticField(Type type, string name, object? value)
        {
            var f = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            f?.SetValue(null, value);
        }

        public static void SetField(object target, string name, object? value)
        {
            for (Type? t = target.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    f.SetValue(target, value);
                    return;
                }
            }
        }

        public static void SetProperty(object target, string name, object? value)
        {
            for (Type? t = target.GetType(); t != null; t = t.BaseType)
            {
                var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && p.SetMethod != null)
                {
                    p.SetValue(target, value);
                    return;
                }
                var bf = t.GetField($"<{name}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                if (bf != null)
                {
                    bf.SetValue(target, value);
                    return;
                }
            }
        }
    }
}
