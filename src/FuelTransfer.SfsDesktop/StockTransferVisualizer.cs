using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using FuelTransfer.Core;
using UnityEngine;

namespace FuelTransfer.SfsDesktop
{
    internal sealed class StockTransferVisualizer
    {
        private sealed class VisualEdge
        {
            public int SourceIndex;
            public int TargetIndex;
            public TransferRoute Route;
            public SfsTankPort Source;
            public SfsTankPort Target;
        }

        private readonly SfsBindings bindings;
        private readonly List<object> savedTransfers = new List<object>();
        private readonly List<VisualEdge> edges = new List<VisualEdge>();
        private IList stockTransfers;
        private int gaugeCount;
        private bool prepared;

        public StockTransferVisualizer(SfsBindings bindings)
        {
            this.bindings = bindings;
        }

        public void Prepare(object drawer, TransferRegistry registry)
        {
            Restore();
            edges.Clear();
            gaugeCount = 0;

            SfsTankPort source = FindFirstSource(registry);
            if (source == null)
            {
                return;
            }

            stockTransfers = bindings.GetStockTransfers(source.Module);
            for (int index = 0; index < stockTransfers.Count; index++)
            {
                savedTransfers.Add(stockTransfers[index]);
            }

            try
            {
                stockTransfers.Clear();
                for (int index = 0;
                    index < registry.FinalizedRoutes.Count;
                    index++)
                {
                    AppendRoute(registry.FinalizedRoutes[index]);
                }

                if (registry.DraftRoute != null)
                {
                    AppendRoute(registry.DraftRoute);
                }

                prepared = gaugeCount > 0;
            }
            catch
            {
                Restore();
                throw;
            }
        }

        public void Complete(object drawer)
        {
            try
            {
                if (!prepared)
                {
                    return;
                }

                object gaugePool = ReadField(drawer, "gauges");
                object linePool = ReadField(drawer, "lines");
                if (GetPoolIndex(gaugePool) != gaugeCount)
                {
                    return;
                }

                IList gauges = GetPoolItems(gaugePool);
                if (edges.Count != 1 ||
                    gaugeCount != 2 ||
                    GetPoolIndex(linePool) != 1)
                {
                    for (int index = 0; index < edges.Count; index++)
                    {
                        DrawLine(linePool, gauges, edges[index]);
                    }
                }
            }
            finally
            {
                Restore();
            }
        }

        public void Restore()
        {
            if (stockTransfers != null)
            {
                stockTransfers.Clear();
                for (int index = 0; index < savedTransfers.Count; index++)
                {
                    stockTransfers.Add(savedTransfers[index]);
                }
            }

            stockTransfers = null;
            savedTransfers.Clear();
            prepared = false;
        }

        private void AppendRoute(TransferRoute route)
        {
            SfsTankPort source = route.Source as SfsTankPort;
            if (source == null || !source.IsValid)
            {
                return;
            }

            int sourceIndex = gaugeCount;
            stockTransfers.Add(bindings.CreateStockTransfer(source.Module));
            gaugeCount++;

            for (int index = 0; index < route.Targets.Count; index++)
            {
                SfsTankPort target = route.Targets[index] as SfsTankPort;
                if (target == null || !target.IsValid)
                {
                    continue;
                }

                int targetIndex = gaugeCount;
                stockTransfers.Add(bindings.CreateStockTransfer(target.Module));
                gaugeCount++;
                edges.Add(new VisualEdge
                {
                    SourceIndex = sourceIndex,
                    TargetIndex = targetIndex,
                    Route = route,
                    Source = source,
                    Target = target
                });
            }
        }

        private static SfsTankPort FindFirstSource(
            TransferRegistry registry)
        {
            if (registry.FinalizedRoutes.Count > 0)
            {
                return registry.FinalizedRoutes[0].Source as SfsTankPort;
            }

            return registry.DraftRoute == null
                ? null
                : registry.DraftRoute.Source as SfsTankPort;
        }

        private static void DrawLine(
            object linePool,
            IList gauges,
            VisualEdge edge)
        {
            object item = InvokeNoArguments(linePool, "GetItem");
            Component component = item as Component;
            if (component == null)
            {
                throw new InvalidOperationException(
                    "The stock fuel-transfer line is not a Unity component.");
            }

            component.gameObject.SetActive(true);
            RectTransform holder = ReadField(item, "holder") as RectTransform;
            RectTransform sourceHolder = ReadField(
                gauges[edge.SourceIndex],
                "holder") as RectTransform;
            RectTransform targetHolder = ReadField(
                gauges[edge.TargetIndex],
                "holder") as RectTransform;
            Behaviour animation = ReadField(
                item,
                "transferAnimation") as Behaviour;
            if (holder == null ||
                sourceHolder == null ||
                targetHolder == null ||
                animation == null)
            {
                throw new InvalidOperationException(
                    "The stock fuel-transfer visual has an incompatible shape.");
            }

            Vector3 delta = targetHolder.localPosition -
                sourceHolder.localPosition;
            holder.localPosition = sourceHolder.localPosition;
            holder.localRotation = Quaternion.Euler(
                0.0f,
                0.0f,
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            holder.sizeDelta = new Vector2(delta.magnitude, 0.0f);
            animation.enabled =
                edge.Route.State == TransferRouteState.Active &&
                edge.Source.Amount > 0.0 &&
                edge.Target.Capacity - edge.Target.Amount > 0.0;
        }

        private static object ReadField(object instance, string name)
        {
            FieldInfo field = instance.GetType().GetField(
                name,
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
            if (field == null)
            {
                throw new MissingFieldException(
                    instance.GetType().FullName,
                    name);
            }

            return field.GetValue(instance);
        }

        private static IList GetPoolItems(object pool)
        {
            PropertyInfo property = pool.GetType().GetProperty(
                "Items",
                BindingFlags.Instance | BindingFlags.Public);
            IList items = property == null
                ? null
                : property.GetValue(pool, null) as IList;
            if (items == null)
            {
                throw new InvalidOperationException(
                    "The stock UI pool has no item list.");
            }

            return items;
        }

        private static int GetPoolIndex(object pool)
        {
            PropertyInfo property = pool.GetType().GetProperty(
                "Index",
                BindingFlags.Instance | BindingFlags.Public);
            if (property == null)
            {
                throw new InvalidOperationException(
                    "The stock UI pool has no index.");
            }

            return Convert.ToInt32(property.GetValue(pool, null));
        }

        private static object InvokeNoArguments(
            object instance,
            string name)
        {
            MethodInfo method = instance.GetType().GetMethod(
                name,
                BindingFlags.Instance | BindingFlags.Public);
            if (method == null)
            {
                throw new MissingMethodException(
                    instance.GetType().FullName,
                    name);
            }

            return method.Invoke(instance, null);
        }
    }
}
