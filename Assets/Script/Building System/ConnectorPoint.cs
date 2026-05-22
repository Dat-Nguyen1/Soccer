using UnityEngine;

/// <summary>
/// Place as a child GameObject on every building prefab at each attachment face.
/// Two ConnectorPoints pair when they are close enough and share a compatible tag.
///
/// Setup per prefab:
///   - Add an empty child called e.g. "Connector_Top", "Connector_Bottom" etc.
///   - Position it at the face centre of the mesh.
///   - Add this component.
///   - Set connectorTag to match what you want to accept ("any", "top", "weapon" etc.)
/// </summary>
public class ConnectorPoint : MonoBehaviour
{
    [Tooltip("'any' pairs with everything. Otherwise both sides must share a tag.")]
    public string connectorTag = "any";

    /// <summary>The EquipmentBase that owns this connector (cached on Awake).</summary>
    public EquipmentBase Owner { get; private set; }

    void Awake() => Owner = GetComponentInParent<EquipmentBase>();

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.color = Color.cyan;
        UnityEditor.Handles.DrawWireDisc(transform.position, transform.up, 0.18f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.25f);
    }
#endif
}