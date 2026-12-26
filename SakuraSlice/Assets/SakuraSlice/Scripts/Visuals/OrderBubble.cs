using UnityEngine;

namespace SakuraSlice
{
    public sealed class OrderBubble : MonoBehaviour
    {
        private ArtPalette art;
        private MeshRenderer moodRenderer;
        private TextMesh quantity;
        private Transform patience, pizza;
        private int lastQuantity=-1;
        private CustomerMood lastMood=(CustomerMood)(-1);
        private bool lastPaid;

        public static OrderBubble Create(ArtPalette art,Transform parent)
        {
            Transform root=art.Group("Customer order bubble",parent,new Vector3(0,2.15f,0));
            root.gameObject.AddComponent<Billboard>();
            OrderBubble bubble=root.gameObject.AddComponent<OrderBubble>();
            bubble.art=art;
            art.Shape("Rounded speech card",art.Mesh("Quad"),art.Textured("Panel",new Color(1,.98f,.92f,.99f)),
                root,new Vector3(0,0,.014f),new Vector3(1.08f,.55f,1));
            bubble.pizza=art.Shape("Pizza order icon",art.Mesh("Quad"),art.Textured("pizza",Color.white),root,
                new Vector3(-.29f,.02f,-.012f),new Vector3(.36f,.36f,1));
            bubble.quantity=art.Text("Order count",root,new Vector3(-.015f,.025f,-.022f),"×1",.067f,ArtPalette.ColorOf("Ink"));
            Transform mood=art.Shape("Customer reaction",art.Mesh("Quad"),art.Textured("happy",Color.white),root,
                new Vector3(.33f,.025f,-.02f),new Vector3(.31f,.31f,1));
            bubble.moodRenderer=mood.GetComponent<MeshRenderer>();
            art.Shape("Patience background",art.Mesh("Quad"),art.Flat(ArtPalette.ColorOf("Blush")),root,
                new Vector3(0,-.191f,-.01f),new Vector3(.77f,.035f,1));
            bubble.patience=art.Shape("Remaining patience",art.Mesh("Quad"),art.Flat(ArtPalette.ColorOf("Mint")),root,
                new Vector3(0,-.191f,-.023f),new Vector3(.77f,.035f,1));
            return bubble;
        }
        public void Refresh(CustomerOrder order,bool rush)
        {
            bool visible=order.Phase==CustomerPhase.Queueing||order.Phase==CustomerPhase.AwaitingWaiter||
                order.Phase==CustomerPhase.ToSeat||order.Phase==CustomerPhase.Leaving;
            if(gameObject.activeSelf!=visible)gameObject.SetActive(visible);
            if(!visible)return;
            CustomerMood mood=order.Mood(rush);
            if(mood!=lastMood)
            {
                moodRenderer.sharedMaterial=art.Textured(mood.ToString().ToLowerInvariant(),Color.white);
                lastMood=mood;
            }
            if(lastQuantity!=order.Quantity||lastPaid!=order.Paid)
            {
                quantity.text=order.Paid&&order.NeedsWaiter?"OK":"×"+order.Quantity;
                lastQuantity=order.Quantity;lastPaid=order.Paid;
                pizza.gameObject.SetActive(!order.Paid||order.NeedsWaiter);
            }
            float remaining=order.Paid?1f:Mathf.Clamp01(1-order.Waited/order.Patience);
            patience.localScale=new Vector3(.77f*Mathf.Max(.01f,remaining),.035f,1);
            patience.localPosition=new Vector3(-.385f+.385f*remaining,-.191f,-.023f);
            patience.GetComponent<MeshRenderer>().sharedMaterial=art.Flat(ArtPalette.ColorOf(remaining<.32f?"Rose":"Mint"));
        }
    }
}
