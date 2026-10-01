using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace NoJaywalking
{
    /// <summary>
    /// Left click toggles <see cref="NoJaywalkingNode"/> on the node under the cursor; right click leaves the tool.
    /// Restricted nodes are drawn as red circles while the tool is active.
    /// </summary>
    public partial class NoJaywalkingToolSystem : ToolBaseSystem
    {
        public const string kToolID = "NoJaywalking.Tool";

        // Hovering a road this close to one of its end nodes picks that node, so mid-block nodes are easy to hit.
        private const float kNodePickRadius = 15f;

        private static readonly Color kRestrictedOutline = new Color(1f, 0.25f, 0.2f, 1f);
        private static readonly Color kRestrictedFill = new Color(1f, 0.25f, 0.2f, 0.35f);
        private static readonly Color kHoverOutline = new Color(1f, 1f, 1f, 0.9f);
        private static readonly Color kHoverFill = new Color(1f, 1f, 1f, 0.12f);

        private OverlayRenderSystem m_OverlayRenderSystem;
        private EntityQuery m_RestrictedNodeQuery;
        private Entity m_HoveredNode;

        public override string toolID => kToolID;

        public override PrefabBase GetPrefab() => null;

        public override bool TrySetPrefab(PrefabBase prefab) => false;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_RestrictedNodeQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<NoJaywalkingNode>(), ComponentType.ReadOnly<Game.Net.Node>() },
                None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
        }

        public override void InitializeRaycast()
        {
            base.InitializeRaycast();
            m_ToolRaycastSystem.typeMask = TypeMask.Net;
            m_ToolRaycastSystem.netLayerMask = Layer.Road | Layer.Pathway | Layer.PublicTransportRoad;
            m_ToolRaycastSystem.collisionMask = CollisionMask.OnGround | CollisionMask.Overground;
        }

        protected override void OnStartRunning()
        {
            base.OnStartRunning();
            applyAction.shouldBeEnabled = true;
            secondaryApplyAction.shouldBeEnabled = true;
            m_HoveredNode = Entity.Null;
        }

        protected override void OnStopRunning()
        {
            m_HoveredNode = Entity.Null;
            base.OnStopRunning();
        }

        protected override JobHandle OnUpdate(JobHandle inputDeps)
        {
            bool pointerOverWorld = (m_ToolRaycastSystem.raycastFlags & (RaycastFlags.DebugDisable | RaycastFlags.UIDisable)) == 0;
            m_HoveredNode = pointerOverWorld ? FindHoveredNode() : Entity.Null;

            if (pointerOverWorld && secondaryApplyAction.WasPressedThisFrame())
            {
                m_ToolSystem.activeTool = m_DefaultToolSystem;
                return inputDeps;
            }
            if (m_HoveredNode != Entity.Null && applyAction.WasPressedThisFrame())
            {
                Toggle(m_HoveredNode);
            }

            DrawOverlay();
            return inputDeps;
        }

        private Entity FindHoveredNode()
        {
            if (!GetRaycastResult(out Entity entity, out RaycastHit hit))
            {
                return Entity.Null;
            }
            EntityManager entityManager = EntityManager;
            if (entityManager.HasComponent<Game.Net.Node>(entity))
            {
                return entity;
            }
            if (!entityManager.HasComponent<Game.Net.Edge>(entity))
            {
                return Entity.Null;
            }
            Game.Net.Edge edge = entityManager.GetComponentData<Game.Net.Edge>(entity);
            float startDistance = math.distance(entityManager.GetComponentData<Game.Net.Node>(edge.m_Start).m_Position.xz, hit.m_HitPosition.xz);
            float endDistance = math.distance(entityManager.GetComponentData<Game.Net.Node>(edge.m_End).m_Position.xz, hit.m_HitPosition.xz);
            if (math.min(startDistance, endDistance) > kNodePickRadius)
            {
                return Entity.Null;
            }
            return startDistance <= endDistance ? edge.m_Start : edge.m_End;
        }

        private void Toggle(Entity node)
        {
            EntityManager entityManager = EntityManager;
            bool restrict = !entityManager.HasComponent<NoJaywalkingNode>(node);
            if (restrict)
            {
                entityManager.AddComponent<NoJaywalkingNode>(node);
            }
            else
            {
                entityManager.RemoveComponent<NoJaywalkingNode>(node);
            }

            // Have LanesModifiedSystem re-send this node's pedestrian lanes to pathfinding: that restores the
            // vanilla edges, and CrossingRestrictionSystem re-restricts them if the node is still marked.
            if (entityManager.HasBuffer<Game.Net.SubLane>(node))
            {
                DynamicBuffer<Game.Net.SubLane> subLanes = entityManager.GetBuffer<Game.Net.SubLane>(node, true);
                NativeList<Entity> lanes = new NativeList<Entity>(subLanes.Length, Allocator.Temp);
                for (int i = 0; i < subLanes.Length; i++)
                {
                    if (entityManager.HasComponent<Game.Net.PedestrianLane>(subLanes[i].m_SubLane))
                    {
                        lanes.Add(subLanes[i].m_SubLane);
                    }
                }
                entityManager.AddComponent<PathfindUpdated>(lanes.AsArray());
                lanes.Dispose();
            }
            Mod.Log.Info($"{(restrict ? "Restricted" : "Released")} node {node.Index}:{node.Version}");
        }

        private void DrawOverlay()
        {
            OverlayRenderSystem.Buffer buffer = m_OverlayRenderSystem.GetBuffer(out JobHandle dependencies);
            dependencies.Complete();
            NativeArray<Game.Net.Node> restricted = m_RestrictedNodeQuery.ToComponentDataArray<Game.Net.Node>(Allocator.Temp);
            for (int i = 0; i < restricted.Length; i++)
            {
                buffer.DrawCircle(kRestrictedOutline, kRestrictedFill, 0.5f, 0, new float2(0f, 1f), restricted[i].m_Position, 10f);
            }
            restricted.Dispose();
            if (m_HoveredNode != Entity.Null)
            {
                float3 position = EntityManager.GetComponentData<Game.Net.Node>(m_HoveredNode).m_Position;
                buffer.DrawCircle(kHoverOutline, kHoverFill, 0.75f, 0, new float2(0f, 1f), position, 16f);
            }
            m_OverlayRenderSystem.AddBufferWriter(default(JobHandle));
        }
    }
}
