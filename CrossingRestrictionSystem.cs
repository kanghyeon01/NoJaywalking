using System;
using Colossal.Serialization.Entities;
using Game;
using Game.Common;
using Game.Net;
using Game.Pathfind;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace NoJaywalking
{
    /// <summary>
    /// Restricts, in pedestrian pathfinding only, the lanes of <see cref="NoJaywalkingNode"/> nodes that cross car lanes
    /// but cannot be deleted, such as a sidewalk carried straight across a side road's mouth. Unmarked crossings
    /// themselves are deleted by <see cref="CrossingRemovalSystem"/>.
    /// </summary>
    public partial class CrossingRestrictionSystem : GameSystemBase
    {
        private const PedestrianLaneFlags kUnsafeCrossing = PedestrianLaneFlags.Unsafe | PedestrianLaneFlags.Crosswalk;

        // Keeps walkers from squeezing past the ends of a partly blocked sidewalk (in 1/255 of the lane).
        private const int kBlockageMargin = 3;

        private PathfindQueueSystem m_PathfindQueueSystem;
        private EntityQuery m_ModifiedLaneQuery;
        private EntityQuery m_RestrictedNodeQuery;
        private bool m_Loaded;
        private bool m_ErrorLogged;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PathfindQueueSystem = World.GetOrCreateSystemManaged<PathfindQueueSystem>();

            // The pedestrian lanes LanesModifiedSystem (re)specified this frame. Lanes that also carry car,
            // track or parking data get a different edge specification there, so they are left out.
            m_ModifiedLaneQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Game.Net.Lane>(),
                    ComponentType.ReadOnly<Game.Net.PedestrianLane>(),
                    ComponentType.ReadOnly<Owner>(),
                },
                Any = new[] { ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadOnly<PathfindUpdated>() },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Game.Net.CarLane>(),
                    ComponentType.ReadOnly<Game.Net.TrackLane>(),
                    ComponentType.ReadOnly<Game.Net.ParkingLane>(),
                },
            });
            m_RestrictedNodeQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<NoJaywalkingNode>(), ComponentType.ReadOnly<Game.Net.SubLane>() },
                None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            // LanesModifiedSystem rebuilds the whole graph from vanilla specs on its next update; redo ours after it.
            m_Loaded = true;
        }

        protected override void OnUpdate()
        {
            try
            {
                if (m_Loaded)
                {
                    m_Loaded = false;
                    int nodes = m_RestrictedNodeQuery.CalculateEntityCount();
                    int lanes = Enqueue(CollectRestrictedNodeLanes());
                    Mod.Log.Info($"Loaded {nodes} no-jaywalking nodes, restricted {lanes} pedestrian lanes.");
                }
                else if (!m_ModifiedLaneQuery.IsEmptyIgnoreFilter)
                {
                    Enqueue(CollectModifiedLanesAtRestrictedNodes());
                }
            }
            catch (Exception e)
            {
                if (!m_ErrorLogged)
                {
                    m_ErrorLogged = true;
                    Mod.Log.Error(e, $"{nameof(CrossingRestrictionSystem)} update failed");
                }
            }
        }

        private NativeList<Entity> CollectRestrictedNodeLanes()
        {
            NativeList<Entity> lanes = new NativeList<Entity>(Allocator.TempJob);
            NativeArray<Entity> nodes = m_RestrictedNodeQuery.ToEntityArray(Allocator.TempJob);
            try
            {
                for (int i = 0; i < nodes.Length; i++)
                {
                    DynamicBuffer<Game.Net.SubLane> subLanes = EntityManager.GetBuffer<Game.Net.SubLane>(nodes[i], true);
                    for (int j = 0; j < subLanes.Length; j++)
                    {
                        lanes.Add(subLanes[j].m_SubLane);
                    }
                }
            }
            finally
            {
                nodes.Dispose();
            }
            return lanes;
        }

        private NativeList<Entity> CollectModifiedLanesAtRestrictedNodes()
        {
            NativeList<Entity> lanes = new NativeList<Entity>(Allocator.TempJob);
            NativeArray<Entity> entities = m_ModifiedLaneQuery.ToEntityArray(Allocator.TempJob);
            NativeArray<Owner> owners = m_ModifiedLaneQuery.ToComponentDataArray<Owner>(Allocator.TempJob);
            try
            {
                for (int i = 0; i < entities.Length; i++)
                {
                    if (EntityManager.HasComponent<NoJaywalkingNode>(owners[i].m_Owner))
                    {
                        lanes.Add(entities[i]);
                    }
                }
            }
            finally
            {
                entities.Dispose();
                owners.Dispose();
            }
            return lanes;
        }

        /// <summary>Queues restricted edge specs for the given lanes, right behind vanilla's own actions. Disposes the list.</summary>
        private int Enqueue(NativeList<Entity> lanes)
        {
            NativeList<UpdateActionData> updates = new NativeList<UpdateActionData>(Allocator.TempJob);
            try
            {
                for (int i = 0; i < lanes.Length; i++)
                {
                    if (TryBuildUpdate(lanes[i], out UpdateActionData update))
                    {
                        updates.Add(update);
                    }
                }
                if (updates.Length != 0)
                {
                    UpdateAction action = new UpdateAction(updates.Length, Allocator.Persistent);
                    action.m_UpdateData.CopyFrom(updates.AsArray());
                    m_PathfindQueueSystem.Enqueue(action, default(JobHandle));
                }
                return updates.Length;
            }
            finally
            {
                updates.Dispose();
                lanes.Dispose();
            }
        }

        /// <summary>
        /// Which part of a pedestrian lane at a restricted node crosses a carriageway without a marked crosswalk.
        /// Marked crosswalks and plain corner sidewalks return false. Unsafe crossings are closed completely.
        /// Any other lane that car lanes run over (e.g. a sidewalk carried straight across a side road's mouth)
        /// is closed only over the stretch the car lanes cover, so sidewalks joining it on either side stay connected.
        /// </summary>
        internal static bool TryGetRestriction(EntityManager entityManager, Entity lane, out bool closed, out byte blockageStart, out byte blockageEnd)
        {
            closed = false;
            blockageStart = 0;
            blockageEnd = 0;
            if (!entityManager.HasComponent<Game.Net.PedestrianLane>(lane)
                || entityManager.HasComponent<Game.Net.CarLane>(lane)
                || entityManager.HasComponent<Game.Net.TrackLane>(lane)
                || entityManager.HasComponent<Game.Net.ParkingLane>(lane))
            {
                return false;
            }

            PedestrianLaneFlags flags = entityManager.GetComponentData<Game.Net.PedestrianLane>(lane).m_Flags;
            if ((flags & kUnsafeCrossing) == PedestrianLaneFlags.Crosswalk)
            {
                return false;
            }
            if ((flags & kUnsafeCrossing) == kUnsafeCrossing)
            {
                closed = true;
                return true;
            }

            if (!entityManager.HasBuffer<LaneOverlap>(lane))
            {
                return false;
            }
            DynamicBuffer<LaneOverlap> overlaps = entityManager.GetBuffer<LaneOverlap>(lane, true);
            int start = int.MaxValue;
            int end = int.MinValue;
            for (int i = 0; i < overlaps.Length; i++)
            {
                LaneOverlap overlap = overlaps[i];
                if (!entityManager.HasComponent<Game.Net.CarLane>(overlap.m_Other))
                {
                    continue;
                }
                start = Math.Min(start, Math.Min(overlap.m_ThisStart, overlap.m_ThisEnd));
                end = Math.Max(end, Math.Max(overlap.m_ThisStart, overlap.m_ThisEnd));
            }
            if (end < start)
            {
                return false;
            }
            start = Math.Max(0, start - kBlockageMargin);
            end = Math.Min(255, end + kBlockageMargin);
            if (start == 0 && end == 255)
            {
                closed = true;
                return true;
            }
            blockageStart = (byte)start;
            blockageEnd = (byte)end;
            return true;
        }

        private bool TryBuildUpdate(Entity lane, out UpdateActionData update)
        {
            update = default;
            EntityManager entityManager = EntityManager;
            if (!entityManager.Exists(lane) || !TryGetRestriction(entityManager, lane, out bool closed, out byte blockageStart, out byte blockageEnd))
            {
                return false;
            }

            Entity prefab = entityManager.GetComponentData<PrefabRef>(lane).m_Prefab;
            if (!entityManager.HasComponent<NetLaneData>(prefab))
            {
                return false;
            }
            Entity pathfindPrefab = entityManager.GetComponentData<NetLaneData>(prefab).m_PathfindPrefab;
            if (!entityManager.HasComponent<PathfindPedestrianData>(pathfindPrefab))
            {
                return false;
            }
            PathfindPedestrianData pathfindData = entityManager.GetComponentData<PathfindPedestrianData>(pathfindPrefab);
            Game.Net.PedestrianLane pedestrianLane = entityManager.GetComponentData<Game.Net.PedestrianLane>(lane);
            Curve curve = entityManager.GetComponentData<Curve>(lane);
            Game.Net.Lane laneData = entityManager.GetComponentData<Game.Net.Lane>(lane);
            if (entityManager.HasComponent<LaneConnection>(lane))
            {
                ApplyLaneConnection(entityManager, ref laneData, entityManager.GetComponentData<LaneConnection>(lane));
            }

            // Rebuild exactly what LanesModifiedSystem sends for a pedestrian lane, then restrict it.
            update = new UpdateActionData
            {
                m_Owner = lane,
                m_StartNode = laneData.m_StartNode,
                m_MiddleNode = laneData.m_MiddleNode,
                m_EndNode = laneData.m_EndNode,
                m_Specification = Game.Pathfind.PathUtils.GetSpecification(curve, pedestrianLane, pathfindData),
                m_Location = Game.Pathfind.PathUtils.GetLocationSpecification(curve),
            };
            Restrict(ref update.m_Specification, closed, blockageStart, blockageEnd);
            if ((pedestrianLane.m_Flags & PedestrianLaneFlags.AllowBicycle) != 0)
            {
                update.m_SecondaryStartNode = update.m_StartNode;
                update.m_SecondaryEndNode = update.m_EndNode;
                update.m_SecondarySpecification = Game.Pathfind.PathUtils.GetBicycleWalkSpecification(curve, pedestrianLane, pathfindData);
                Restrict(ref update.m_SecondarySpecification, closed, blockageStart, blockageEnd);
            }
            return true;
        }

        private static void Restrict(ref PathSpecification specification, bool closed, byte blockageStart, byte blockageEnd)
        {
            if (closed)
            {
                // The pathfinder never connects into an edge whose methods don't overlap the request
                // (PathfindJobs.DisallowConnection), so no route can step onto it.
                specification.m_Methods = 0;
                return;
            }
            // PathfindJobs.IsValidDelta rejects any traversal that passes through [start, end];
            // no pathfind request ignores HasBlockage.
            specification.m_Rules |= RuleFlags.HasBlockage;
            specification.m_BlockageStart = blockageStart;
            specification.m_BlockageEnd = blockageEnd;
        }

        // Mirrors LanesModifiedSystem.CheckLaneConnections.
        private static void ApplyLaneConnection(EntityManager entityManager, ref Game.Net.Lane lane, LaneConnection laneConnection)
        {
            if (laneConnection.m_StartLane != Entity.Null && entityManager.HasComponent<Game.Net.Lane>(laneConnection.m_StartLane))
            {
                lane.m_StartNode = new PathNode(entityManager.GetComponentData<Game.Net.Lane>(laneConnection.m_StartLane).m_MiddleNode, laneConnection.m_StartPosition);
            }
            if (laneConnection.m_EndLane != Entity.Null && entityManager.HasComponent<Game.Net.Lane>(laneConnection.m_EndLane))
            {
                lane.m_EndNode = new PathNode(entityManager.GetComponentData<Game.Net.Lane>(laneConnection.m_EndLane).m_MiddleNode, laneConnection.m_EndPosition);
            }
        }
    }
}
