using UnityEngine;

namespace GullyVerse
{
    [RequireComponent(typeof(CharacterInput))]
    public sealed class NeighbourhoodGuide : MonoBehaviour
    {
        private CharacterInput controls;
        private NeighbourhoodSite[] sites;
        private float openedUntil;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private Cricket.CricketSession activity;
        private const string CricketId = "neem-gali.cricket.street-01";

        public NeighbourhoodSite Nearby { get; private set; }
        public string LastOpenedId { get; private set; }

        private void Start()
        {
            controls = GetComponent<CharacterInput>();
            sites = FindObjectsByType<NeighbourhoodSite>(FindObjectsSortMode.None);
            if (Application.isMobilePlatform)
                Application.targetFrameRate = 30;
        }

        private void Update()
        {
            if (activity != null && activity.Active)
                return;
            NeighbourhoodSite best = null;
            float distance = float.PositiveInfinity;
            foreach (var site in sites)
            {
                float sqr = (site.transform.position - transform.position).sqrMagnitude;
                if (sqr < distance && site.Contains(transform.position))
                {
                    best = site;
                    distance = sqr;
                }
            }
            if (best != Nearby)
                openedUntil = 0;
            Nearby = best;
            if (Nearby != null && controls.Interact)
            {
                LastOpenedId = Nearby.Id;
                openedUntil = Time.unscaledTime + 5;
                if (Nearby.Id == CricketId)
                {
                    activity ??= gameObject.AddComponent<Cricket.CricketSession>();
                    activity.Enter(this);
                }
            }
        }

        internal void CloseActivity() => openedUntil = 0;

        private void OnGUI()
        {
            if ((activity != null && activity.Active) || Event.current.type != EventType.Repaint)
                return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize=18, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleLeft };
                bodyStyle = new GUIStyle(GUI.skin.label) { fontSize=13, wordWrap=true, alignment=TextAnchor.MiddleLeft };
            }
            Rect safe=Screen.safeArea;
            float top=Screen.height-safe.yMax+14;
            DrawPanel(new Rect(safe.xMin+16,top,216,59),"NEEM GALI",
                Nearby != null ? Nearby.Title : "GullyVerse");
            if (Nearby == null || string.IsNullOrWhiteSpace(Nearby.Detail))
                return;
            bool opened = Time.unscaledTime < openedUntil;
            float width=Mathf.Min(safe.width-30,390);
            string action=Application.isMobilePlatform ? "Tap Interact to look around" : "E  ·  Look around";
            if (Nearby.Id == CricketId)
            {
                opened = false;
                action = Application.isMobilePlatform ? "Tap Interact to play" : "E  ·  Play cricket";
            }
            DrawPanel(new Rect(safe.center.x-width/2, Screen.height-safe.yMin-(Application.isMobilePlatform ? 134 : 85),
                width,opened?76:61), Nearby.Title, opened ? Nearby.Detail : action);
        }

        private void DrawPanel(Rect panel,string title,string detail)
        {
            var old=GUI.color;
            GUI.color=new Color(.045f,.080f,.084f,.90f);
            GUI.DrawTexture(panel,Texture2D.whiteTexture);
            GUI.color=new Color(.99f,.79f,.42f);
            GUI.DrawTexture(new Rect(panel.x,panel.y,4,panel.height),Texture2D.whiteTexture);
            GUI.color=old;
            GUI.Label(new Rect(panel.x+14,panel.y+4,panel.width-22,25),title,titleStyle);
            GUI.Label(new Rect(panel.x+14,panel.y+29,panel.width-24,panel.height-31),detail,bodyStyle);
        }
    }
}
