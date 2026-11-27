using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace NoJaywalking
{
    /// <summary>
    /// Deletes the unmarked road crossings of <see cref="NoJaywalkingNode"/> nodes right after the lanes are generated,
    /// the same way the game's lane system deletes lanes it no longer generates. Runs before LaneReferencesSystem, so
    /// sub-lane lists, lane overlaps, traffic light groups and the pathfinding graph are all built without them.
    /// Walkers whose route still uses a removed crossing find a new route when they reach it, as with any removed lane.
    /// </summary>
    public partial class CrossingRemovalSystem : GameSystemBase
    {
        private const PedestrianLaneFlags kUnsafeCrossing = PedestrianLaneFlags.Unsafe | PedestrianLaneFlags.Crosswalk;

        private EntityQuery m_GeneratedLaneQuery;
        private EntityQuery m_RestrictedNodeQuery;
        private ComponentTypeSet m_AppliedTypes;

        protected override void OnCreate()
        {
            base.OnCreate();
            // Pedestrian lanes the lane system created or kept this frame.
            m_GeneratedLaneQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Lane>(),
                    ComponentType.ReadOnly<PedestrianLane>(),
                    ComponentType.ReadOnly<Owner>(),
                },
                Any = new[] { ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Updated>() },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<CarLane>(),
                    ComponentType.ReadOnly<TrackLane>(),
                    ComponentType.ReadOnly<ParkingLane>(),
                    ComponentType.ReadOnly<SecondaryLane>(),
                },
            });
            m_RestrictedNodeQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<NoJaywalkingNode>(), ComponentType.ReadOnly<Node>() },
                None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
            // What the lane system strips from a lane it deletes.
            m_AppliedTypes = new ComponentTypeSet(ComponentType.ReadWrite<Applied>(), ComponentType.ReadWrite<Created>(), ComponentType.ReadWrite<Updated>());
        }

        protected override void OnUpdate()
        {
            if (m_GeneratedLaneQuery.IsEmptyIgnoreFilter || m_RestrictedNodeQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            EntityManager entityManager = EntityManager;
            NativeArray<Entity> lanes = m_GeneratedLaneQuery.ToEntityArray(Allocator.Temp);
            NativeArray<PedestrianLane> pedestrianLanes = m_GeneratedLaneQuery.ToComponentDataArray<PedestrianLane>(Allocator.Temp);
            NativeArray<Owner> owners = m_GeneratedLaneQuery.ToComponentDataArray<Owner>(Allocator.Temp);
            NativeList<Entity> removed = new NativeList<Entity>(Allocator.Temp);
            try
            {
                for (int i = 0; i < lanes.Length; i++)
                {
                    // Flags first: they are already in hand, the owner check needs a lookup.
                    if ((pedestrianLanes[i].m_Flags & kUnsafeCrossing) == kUnsafeCrossing
                        && entityManager.HasComponent<NoJaywalkingNode>(owners[i].m_Owner))
                    {
                        removed.Add(lanes[i]);
                    }
                }
                if (removed.Length != 0)
                {
                    entityManager.RemoveComponent(removed.AsArray(), m_AppliedTypes);
                    entityManager.AddComponent<Deleted>(removed.AsArray());
                    Mod.Log.Info($"Removed {removed.Length} unmarked crossings.");
                }
            }
            finally
            {
                removed.Dispose();
                owners.Dispose();
                pedestrianLanes.Dispose();
                lanes.Dispose();
            }
        }
    }
}
