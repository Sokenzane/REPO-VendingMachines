using System;
using System.Collections.Generic;
using static VendingMachines.DevCommand;
using static VendingMachines.Lang;

namespace VendingMachines
{
    // The same commands, for the Dev Menu's F9 window. The eight "Give" lines are one line there.
    internal sealed partial class DevMenu
    {
        // Rows of Action(): six products, the kibble, the $5K ticket.
        static readonly int[] Gifts = { 4, 5, 6, 7, 8, 9, 12, 10 };
        int gift;

        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Level() => !Manager.InLevel || !PlayerAvatar.instance ? T("Only inside a level.", "Seulement dans un niveau.")
                : !Manager.Host ? T("Host only.", "Hôte seulement.") : null;
            string Machine() => Level() ?? (Nearest() == null ? T("No machine in this level yet.", "Aucun distributeur dans ce niveau.") : null);
            Func<string> Do(int row) => () => { choice = row; return Go(); };
            string GiftName() => Gifts[gift] == 10 ? T("$5K ticket", "Bon de 5 000 $") : Name(Gifts[gift] == 12 ? Product.Kibble : (Product)(Gifts[gift] - 4));

            yield return Make("give", Items, () => T("Give a product", "Donner un produit"), () => { choice = Gifts[gift]; return Go(); },
                GiftName, step => gift = (gift + step + Gifts.Length) % Gifts.Length, null, Level);
            yield return Make("valuable", Items, () => Action(11), Do(11), blocked: Level);
            yield return Make("place", Items, () => T("Place a machine in front of me", "Placer un distributeur devant moi"), Do(0), blocked: Level);
            yield return Make("credit", Money, () => T("Add $10K to the nearest machine", "Ajouter 10 000 $ au distributeur"), Do(1), blocked: Machine);
            yield return Make("jam", Actions, () => Action(3), Do(3), on: () => Manager.InLevel && PlayerAvatar.instance && Nearest() is Machine m && m.ForceJam, blocked: Machine);
            yield return Make("breakdown", Actions, () => Action(13), Do(13), on: () => Manager.InLevel && PlayerAvatar.instance && Nearest() is Machine m && m.ForceBreak, blocked: Machine);
            yield return Make("restock", Draws, () => Action(2), Do(2), blocked: Machine);
        }
    }
}
