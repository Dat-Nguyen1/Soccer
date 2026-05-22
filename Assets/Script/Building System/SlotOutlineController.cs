using UnityEngine;

public class SlotOutlineController : MonoBehaviour
{
    [SerializeField] Renderer _outlineRenderer;
    [SerializeField] int _outlineMaterialIndex = 1;

    public void Show(string property, float scale)
    {
        if (_outlineRenderer == null) return;
        var mats = _outlineRenderer.materials;
        mats[_outlineMaterialIndex].SetFloat(property, scale);
        _outlineRenderer.materials = mats;
    }

    public void Hide(string property)
    {
        if (_outlineRenderer == null) return;
        var mats = _outlineRenderer.materials;
        mats[_outlineMaterialIndex].SetFloat(property, 1f);
        _outlineRenderer.materials = mats;
    }
}