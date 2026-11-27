using Colossal.Serialization.Entities;
using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Entities;

namespace NoJaywalking
{
    /// <summary>
    /// Once after a save loads, has the lanes of every <see cref="NoJaywalkingNode"/> node rebuilt, so crossings that are
    /// still in the save (from version 1.0.0, or from playing without the mod) get removed by <see cref="CrossingRemovalSystem"/>.
    /// Runs before the lane system in the same frame.
    /// </summary>
    public partial class RestrictedNodeRefreshSystem : GameSystemBase
    {
        private EntityQuery m_RestrictedNodeQuery;
        private bool m_Loaded;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_RestrictedNodeQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<NoJaywalkingNode>(), ComponentType.ReadOnly<Node>() },
                None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            m_Loaded = true;
        }

        protected override void OnUpdate()
        {
            if (!m_Loaded)
            {
                return;
            }
            m_Loaded = false;
            if (!m_RestrictedNodeQuery.IsEmptyIgnoreFilter)
            {
                Mod.Log.Info($"Rebuilding lanes of {m_RestrictedNodeQuery.CalculateEntityCount()} no-jaywalking nodes.");
                EntityManager.AddComponent<Updated>(m_RestrictedNodeQuery);
            }
        }
    }
}
