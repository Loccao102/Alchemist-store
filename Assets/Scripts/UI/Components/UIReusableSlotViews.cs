using System;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Components
{
    /// <summary>
    /// Reusable View-Holder for Customer Order cards on the main studio screen.
    /// Pre-allocated once during BuildCompleteUI() so serving/spawning customers
    /// mutates existing UI components with zero GameObject/GC allocation.
    /// </summary>
    public sealed class CustomerOrderSlotView
    {
        public string BoundOrderId;
        public RectTransform RootCard;
        public Image PortraitImage;
        public Text NameAndNeedLabel;
        public Text DialogueLabel;
        public RectTransform PatienceFillRect;
        public Image ServeButtonBg;
        public Text ServeButtonLabel;
        public Action CurrentServeAction;

        public void InvokeServe()
        {
            CurrentServeAction?.Invoke();
        }
    }

    /// <summary>
    /// Reusable View-Holder for Potion Shelf quick-bar slots.
    /// Eliminates Destroy/Instantiate churn every time a potion is brewed or sold.
    /// </summary>
    public sealed class PotionShelfSlotView
    {
        public RectTransform RootSlot;
        public Image BottleImage;
        public Text InfoLabel;
        public Action CurrentSellAction;

        public void InvokeSell()
        {
            CurrentSellAction?.Invoke();
        }
    }
}

