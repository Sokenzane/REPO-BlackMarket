using System.Collections.Generic;

namespace BlackMarket
{
    // French names and descriptions of this mod's config options (see LangConfig.cs).
    internal static partial class Lang
    {
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["Language"] = "Langue",
            ["1. General"] = "1. Général",
            ["General"] = "Général",
            ["Enabled"] = "Activé",
            ["RewardK"] = "Récompense (K)",
            ["DevMenuEnabled"] = "Menu de test activé",
            ["DevMenuKey"] = "Touche du menu de test",
            ["Volume"] = "Volume",
            ["2. Stock"] = "2. Stock",
            ["3. Trade"] = "3. Échanges",
            ["4. Vendor"] = "4. Vendeur",
            ["5. Developer"] = "5. Développeur",
            ["SpawnChancePercent"] = "Chance d'apparition (%)",
            ["SellGrenades"] = "Vend des grenades",
            ["SellHealth"] = "Vend des soins",
            ["SellDrones"] = "Vend des drones",
            ["SellWeapons"] = "Vend des armes",
            ["SellOther"] = "Vend d'autres objets",
            ["PriceMinPercent"] = "Prix min (%)",
            ["PriceMaxPercent"] = "Prix max (%)",
            ["TrapChancePercent"] = "Chance de piège (%)",
            ["TrapFuseSeconds"] = "Mèche du piège (s)",
            ["SettleSeconds"] = "Temps de pose (s)",
            ["ConfirmSeconds"] = "Compte à rebours (s)",
            ["KeepGoodsAfterLevel"] = "Garder les achats après le niveau",
            ["LanternReach"] = "Portée de la lanterne",
            ["LanternBrightness"] = "Luminosité de la lanterne",
            ["LanternWakeDistance"] = "Distance d'allumage de la lanterne",
            ["SnickerEnabled"] = "Ricanements",
            ["SnickerVolume"] = "Volume des ricanements",
            ["SnickerDistance"] = "Distance des ricanements",
            ["ShowStockPanel"] = "Afficher le stock",
            ["ShowRealItems"] = "Vrais modèles d'objets",
            ["SculptedModel"] = "Modèle sculpté",
            ["PickReach"] = "Portée de prise",
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["1. General|Enabled"] = "Active ou coupe le vendeur louche (lu chez l'hôte).",
            ["1. General|SpawnChancePercent"] = "Chance que le vendeur apparaisse sur un niveau.",
            ["2. Stock|SellGrenades"] = "Sa malle peut contenir une grenade.",
            ["2. Stock|SellHealth"] = "Sa malle peut contenir un soin (potion).",
            ["2. Stock|SellDrones"] = "Sa malle peut contenir un drone.",
            ["2. Stock|SellWeapons"] = "Sa malle peut contenir une arme (corps à corps ou arme à feu).",
            ["2. Stock|SellOther"] = "Autorise aussi les autres objets du magasin (mines, traceurs, outils...) quand une catégorie au-dessus n'a rien à proposer.",
            ["2. Stock|PriceMinPercent"] = "Prix le plus bas, en pourcentage du prix normal au magasin (une vraie affaire).",
            ["2. Stock|PriceMaxPercent"] = "Prix le plus haut, en pourcentage du prix normal au magasin (une arnaque).",
            ["3. Trade|TrapChancePercent"] = "Chance qu'un achat arrive avec une surprise : une grenade allumée lâchée à côté de tes achats.",
            ["3. Trade|TrapFuseSeconds"] = "Mèche de la grenade surprise, en secondes. Cours.",
            ["3. Trade|SettleSeconds"] = "Temps pendant lequel un objet de valeur doit rester immobile sur le plateau avant que le vendeur commence à compter.",
            ["3. Trade|ConfirmSeconds"] = "Compte à rebours avant qu'un objet laissé sur le plateau devienne du crédit d'équipe. Reprends-le avant la fin pour annuler.",
            ["3. Trade|KeepGoodsAfterLevel"] = "Les objets achetés au vendeur s'ajoutent à vos achats : ils reviennent dans le camion au niveau suivant comme ceux du magasin. Coupé : ils ne durent que ce niveau.",
            ["4. Vendor|LanternReach"] = "Portée de la lumière de la lanterne (réglage local).",
            ["4. Vendor|LanternBrightness"] = "Luminosité de la lanterne (réglage local).",
            ["4. Vendor|LanternWakeDistance"] = "Sa lanterne ne s'allume que quand tu t'approches à cette distance (mètres). Plus loin il attend dans le noir, seuls ses yeux brillent (réglage local).",
            ["4. Vendor|SnickerEnabled"] = "Le vendeur ricane quand tu t'approches et après chaque affaire (réglage local).",
            ["4. Vendor|SnickerVolume"] = "Volume des ricanements (réglage local).",
            ["4. Vendor|SnickerDistance"] = "Il ricane quand tu t'approches à cette distance (réglage local).",
            ["4. Vendor|ShowStockPanel"] = "Affiche le stock et les prix du vendeur quand tu es près de lui (réglage local).",
            ["4. Vendor|ShowRealItems"] = "Montre les vrais modèles d'objets sur sa malle. Coupé : des formes simples (réglage local).",
            ["4. Vendor|SculptedModel"] = "Utilise le modèle sculpté détaillé pour le vendeur. Coupé : l'ancien modèle simple (réglage local, s'applique au prochain vendeur qui apparaît).",
            ["4. Vendor|PickReach"] = "Distance max entre toi et un objet de sa malle pour le prendre avec la touche Interagir (réglage local).",
            ["5. Developer|DevMenuEnabled"] = "Active le menu de dev / test (hôte seulement). Il peut déplacer le vendeur et forcer des affaires : laisse-le coupé en partie normale.",
            ["5. Developer|DevMenuKey"] = "Touche qui ouvre ou ferme le menu de test. F8 est le tableau de Taxman Contracts, F9 le Sokenzane Dev Hub.",
        };
    }
}
