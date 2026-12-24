using UnityEngine;

namespace VendingMachines
{
    internal sealed partial class Manager
    {
        int focus = -1, button = -1;
        string prompt, about;
        bool warn;
        readonly Hud hud = new Hud();

        void InputTick()
        {
            focus = button = -1;
            prompt = about = null;
            warn = false;
            var me = PlayerAvatar.instance;
            if (!me || me.isDisabled || me.deadSet || !me.physGrabber || !Camera.main ||
                (MenuManager.instance && MenuManager.instance.currentMenuPage) ||
                !SemiFunc.NoTextInputsActive() || (DevMenu.Instance && DevMenu.Instance.IsOpen)) return;
            var cam = Camera.main.transform;
            bool pressed = SemiFunc.InputDown(InputKey.Interact);
            var grab = me.physGrabber;
            var held = grab.grabbed && grab.grabbedPhysGrabObject ? grab.grabbedPhysGrabObject.GetComponent<Goods>() : null;
            if (held && Rules.Usable(held.Kind) && !held.Used && !held.Armed)
            {
                string key = Hud.Interact;
                prompt = held.Kind switch
                {
                    Product.Foam => Lang.T($"Aim at loot, press {key} to spray", $"Vise un objet, {key} pour pulvériser"),
                    Product.Smoke => Lang.T($"Press {key} to throw", $"Appuie sur {key} pour lancer"),
                    Product.Flare when cam.forward.y < -.65f => Lang.T($"Press {key} to light and drop", $"Appuie sur {key} pour allumer et lâcher"),
                    Product.Flare => Lang.T($"Press {key} to light and throw", $"Appuie sur {key} pour allumer et lancer"),
                    Product.Mystery => Lang.T($"Press {key} to tear it open", $"Appuie sur {key} pour le déchirer"),
                    Product.Can when me.playerHealth && me.playerHealth.health >= me.playerHealth.maxHealth => Lang.T("Your health is full", "Ta santé est au maximum"),
                    _ => Lang.T($"Press {key} to use", $"Appuie sur {key} pour utiliser")
                };
                about = Lang.Name(held.Kind);
                if (held.Kind == Product.Kibble)
                {
                    string dog = PetLink.Name;
                    if (!PetLink.HasPet) prompt = Lang.T("Nobody here eats this", "Personne ici ne mange ça");
                    else if (PetLink.Food >= 95) prompt = Lang.T($"{dog} is full", $"{dog} n'a plus faim");
                    else prompt = Lang.T($"Press {key} next to {dog} to feed it", $"Appuie sur {key} près de {dog} pour le nourrir");
                }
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
            if (button == Knock) prompt = Lang.T($"Press {Hud.Interact} to thump it", $"Appuie sur {Hud.Interact} pour donner un coup");
            else if (button == Return)
            {
                if (machine.Credit > 0) prompt = Lang.T($"Press {Hud.Interact} to get your ${machine.Credit} back", $"Appuie sur {Hud.Interact} pour récupérer tes ${machine.Credit}");
                else prompt = Lang.T("No credit to give back", "Aucun crédit à rendre");
            }
            else
            {
                string name = Lang.Name((Product)machine.Stock[button]);
                int price = machine.Prices[button];
                prompt = Lang.T($"Press {Hud.Interact} to buy {name}", $"Appuie sur {Hud.Interact} pour acheter : {name}");
                warn = machine.Credit < price;
                about = warn ? Lang.T($"${price}, ${price - machine.Credit} short", $"${price}, il manque ${price - machine.Credit}") : "$" + price;
            }
            if (pressed) Request(focus, button, machine.Revision);
        }

        void LateUpdate()
        {
            if (prompt == null || !InLevel || Hud.MenuOpen) { hud.Hide(); return; }
            hud.Begin(transform);
            hud.Prompt(prompt, about, warn);
            hud.End();
        }
    }
}
