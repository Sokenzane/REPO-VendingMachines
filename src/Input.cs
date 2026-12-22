using UnityEngine;

namespace VendingMachines
{
    internal sealed partial class Manager
    {
        int focus = -1, button = -1;
        string prompt;

        void InputTick()
        {
            focus = button = -1;
            prompt = null;
            var me = PlayerAvatar.instance;
            if (!me || me.isDisabled || me.deadSet || !me.physGrabber || !Camera.main ||
                (MenuManager.instance && MenuManager.instance.currentMenuPage) ||
                !SemiFunc.NoTextInputsActive() || (DevMenu.Instance && DevMenu.Instance.IsOpen)) return;
            var cam = Camera.main.transform;
            bool pressed = SemiFunc.InputDown(InputKey.Interact);
            var grab = me.physGrabber;
            var held = grab.grabbed && grab.grabbedPhysGrabObject ? grab.grabbedPhysGrabObject.GetComponent<Goods>() : null;
            if (held && held.Kind <= Product.Mystery && !held.Used && !held.Armed)
            {
                string hint = held.Kind switch
                {
                    Product.Foam => Lang.T("Aim at loot and spray", "Viser un objet et pulvériser"),
                    Product.Smoke => Lang.T("Throw", "Lancer"),
                    Product.Flare when cam.forward.y < -.65f => Lang.T("Light and drop", "Allumer et lâcher"),
                    Product.Flare => Lang.T("Light and throw", "Allumer et lancer"),
                    Product.Mystery => Lang.T("Tear", "Déchirer"),
                    Product.Can when me.playerHealth && me.playerHealth.health >= me.playerHealth.maxHealth => Lang.T("Health full", "Santé au maximum"),
                    _ => Lang.T("Use", "Utiliser")
                };
                prompt = Lang.Name(held.Kind) + "   [E] " + hint;
                if (pressed) Request(Prefabs.Id(held), Use, 0);
                return;
            }
            if (!Physics.Raycast(cam.position, cam.forward, out var hit, 2, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore)) return;
            var cabinet = hit.collider.GetComponent<Cabinet>();
            if (!cabinet || cabinet.Index >= State.Machines.Count) return;
            focus = cabinet.Index;
            button = cabinet.Aim(hit.point);
            if (button < 0) return;
            var machine = State.Machines[focus];
            if (button < 5 && machine.Stock[button] < 0) { prompt = Lang.Sold; return; }
            prompt = "[E] " + (button == Knock ? Lang.Thump : button == Return ? Lang.Refund + "  $" + machine.Credit : Cabinet.Offer(machine, button));
            if (pressed) Request(focus, button, machine.Revision);
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(prompt) || !InLevel) return;
            float w = Mathf.Min(Screen.width, 480);
            GUI.Box(new Rect((Screen.width - w) * .5f, Screen.height * .61f, w, 30), prompt);
        }
    }
}
