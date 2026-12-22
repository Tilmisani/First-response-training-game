using UnityEngine;

namespace FirstResponse
{
    [RequireComponent(typeof(Station))]
    public sealed class AedTrainer : MonoBehaviour
    {
        public Renderer indicator, shockKey;
        public Station prep, pickup;
        public Transform trayPads;
        public Transform cursorPad;
        public Transform[] sites;
        public GameObject[] outlines;
        public GameObject[] attached;
        public LineRenderer[] leads;
        MaterialPropertyBlock block;

        public void PrepareChest(CasualtyActor casualty) => casualty.SetChestExposed(true);

        public void ResetTrainer(Attempt attempt)
        {
            ShowGuides(false, attempt);
            ShowPlaced(attempt);
            SetPhase(AedPhase.AwaitingDevice);
        }

        public void Refresh(Attempt attempt, bool carrying)
        {
            SetPhase(attempt.Aed);
            bool ready = attempt.Aed == AedPhase.Pads;
            prep.gameObject.SetActive(ready && !attempt.Has("bareChest"));
            pickup.gameObject.SetActive(ready && attempt.Has("bareChest") && !carrying &&
                (!attempt.Has("padA") || !attempt.Has("padB")));
            int usedPads = (attempt.Has("padA") ? 1 : 0) + (attempt.Has("padB") ? 1 : 0) + (carrying ? 1 : 0);
            trayPads.gameObject.SetActive(ready && usedPads < 2);
            trayPads.GetChild(1).gameObject.SetActive(usedPads == 0);
        }

        public void ShowGuides(bool visible, Attempt attempt)
        {
            for (int i = 0; i < outlines.Length; i++)
                outlines[i].SetActive(visible && !attempt.Has(i == 0 ? "padA" : "padB"));
            cursorPad.gameObject.SetActive(visible);
        }

        public void ShowPlaced(Attempt attempt)
        {
            attached[0].SetActive(attempt.Has("padA"));
            attached[1].SetActive(attempt.Has("padB"));
        }

        void LateUpdate()
        {
            if (leads == null) return;
            for (int i = 0; i < leads.Length; i++)
            {
                var lead = leads[i];
                lead.enabled = attached[i].activeSelf;
                if (!lead.enabled) continue;
                Vector3 outlet = transform.TransformPoint(.204f, .067f, .017f);
                var pad = attached[i].transform;
                Vector3 end = pad.TransformPoint(0, .006f, .067f);
                Vector3 approach = Vector3.Lerp(outlet, end, .70f) + Vector3.up * .073f;
                lead.SetPosition(0, outlet);
                lead.SetPosition(1, Vector3.Lerp(outlet, end, .29f) + Vector3.up * .035f);
                lead.SetPosition(2, approach);
                lead.SetPosition(3, end);
            }
        }

        public string SiteAt(Ray ray, Attempt attempt)
        {
            if (attempt.Aed != AedPhase.Pads || !attempt.Has("bareChest")) return null;
            for (int i = 0; i < sites.Length; i++)
            {
                string key = i == 0 ? "padA" : "padB";
                if (!attempt.Has(key) && SkinSurface.AimAt(sites[i], ray, .14f, .17f)) return key;
            }
            return null;
        }

        public void AimPad(Ray ray, Attempt attempt)
        {
            if (!cursorPad.gameObject.activeSelf) return;
            string near = SiteAt(ray, attempt);
            if (near != null)
            {
                var site = sites[near == "padA" ? 0 : 1];
                cursorPad.SetPositionAndRotation(site.position + site.up * .014f, Quaternion.LookRotation(
                    Vector3.ProjectOnPlane(site.forward, Vector3.up), Vector3.Slerp(site.up, Vector3.up, .5f)));
            }
            else
            {
                // A small offset keeps the carried pad from obscuring the pointer.
                cursorPad.SetPositionAndRotation(ray.GetPoint(.63f) + transform.right * .09f,
                    Quaternion.LookRotation(Vector3.Cross(ray.direction, Vector3.right), -ray.direction));
            }
        }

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
            if (!shockKey) return;
            block.SetColor("_Color", phase == AedPhase.Shock ? color : new Color(.22f, .15f, .10f));
            shockKey.SetPropertyBlock(block);
        }
    }
}
