using UnityEngine;

namespace FirstResponse
{
    [RequireComponent(typeof(Station))]
    public sealed class AedTrainer : MonoBehaviour
    {
        public Renderer indicator;
        public Renderer shockKey;
        MaterialPropertyBlock block;

        public void SetPhase(AedPhase phase)
        {
            block ??= new MaterialPropertyBlock();
            indicator.GetPropertyBlock(block);
            var color = phase switch
            {
                AedPhase.Shock => Mathf.Repeat(Time.time * 3, 1) < .5f ? new Color(1, .3f, .07f) : Color.gray,
                AedPhase.Analyzing => Color.yellow,
                AedPhase.AwaitingDevice or AedPhase.Power => Color.black,
                _ => new Color(.15f, .9f, .57f)
            };
            block.SetColor("_Color", color);
            indicator.SetPropertyBlock(block);
            if (shockKey)
            {
                block.SetColor("_Color", phase == AedPhase.Shock ? color : new Color(.22f, .15f, .10f));
                shockKey.SetPropertyBlock(block);
            }
        }
    }
}
