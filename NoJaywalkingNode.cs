using Colossal.Serialization.Entities;
using Unity.Entities;

namespace NoJaywalking
{
    /// <summary>
    /// Tag on a net node where crossing the road without a marked crosswalk is forbidden.
    /// Saved with the city. Without the mod the loader logs "Not serializable type" and drops the tag.
    /// </summary>
    public struct NoJaywalkingNode : IComponentData, IQueryTypeParameter, IEmptySerializable
    {
    }
}
