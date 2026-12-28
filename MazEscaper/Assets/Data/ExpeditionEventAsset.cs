using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: zdarzenie podczas wyprawy (GDD 7.4) do edycji w Inspectorze. ToDefinition daje ExpeditionEventDefinition.
    /// Opcje i skutki są zagnieżdżone (opcja: czym się płaci i jeden pewny skutek).
    /// </summary>
    [CreateAssetMenu(fileName = "ExpeditionEvent", menuName = "MazEscaper/Expedition Event")]
    public class ExpeditionEventAsset : ScriptableObject
    {
        [Serializable]
        public class EffectData
        {
            [Tooltip("Co się stało; {name} zastępuje imię rannego albo osoby, która to zrobiła.")]
            [TextArea] public string text = "";
            public int timeCost;
            public bool woundsMember;
            public bool worsensWound;
            public int bonusLootPercent;
            public bool turnBack;
            public bool staysNight;
            [Tooltip("Znalezisko: surowiec trafia do magazynu po powrocie ekipy.")]
            public bool hasFind;
            public ResourceType findResource = ResourceType.Wood;
            public int findAmount;
            [Tooltip("Tyle losowych części z rodzajów tej gry (rozbrojona pułapka); {part} w tekście zastępują ich nazwy.")]
            public int findParts;
            [Tooltip("Ślad: wskazówka o położeniu Komory albo Wyjścia.")]
            public bool givesClue;
            [Tooltip("Komora mechanizmu: ekipa niesie element ucieczki, trafia do osady po powrocie.")]
            public bool takesElement;

            [Tooltip("Skrytka rzemieślnika: 1 albo 2 = który schemat zabiera ekipa, 0 = żaden. {schematic} w tekście i nazwie opcji to jego nazwa.")]
            [Range(0, SchematicRules.OffersPerStash)] public int schematicOffer;

            public ExpeditionEffect ToEffect()
            {
                return new ExpeditionEffect(text, timeCost, woundsMember, worsensWound, bonusLootPercent, turnBack, staysNight,
                    hasFind ? findResource : (ResourceType?)null, hasFind ? findAmount : 0, givesClue,
                    takesElement, findParts, schematicOffer);
            }
        }

        [Serializable]
        public class OptionData
        {
            public string id = "";
            public string label = "";
            [TextArea] public string hint = "";
            public EffectData effect = new EffectData();
            [Tooltip("None: bez kości. Single: kość X+, Sum: suma X+, Pair: dwie równe kości X+.")]
            public DiceRequirementKind requirement = DiceRequirementKind.None;
            public int requirementValue = 1;
            [Tooltip("Przy osobie: ta cecha robi to bez stresu. Przy kościach: obniża wymaganie o traitPips.")]
            public TraitAsset trait;
            public int traitPips;
            [Tooltip("Opcja tylko dla ekipy co najmniej tylu osób (0 = każda).")]
            public int minCrew;
            [Tooltip("Robi to wskazana osoba (raz na wyprawę) i dostaje stress.")]
            public bool needsMember;
            public int stress;
            [Tooltip("Tylko osoba z cechą trait.")]
            public bool expertOnly;
            [Tooltip("Robi to jeden z tych przedmiotów i traci użycie (Łom albo Rozpórka).")]
            public List<EquipmentAsset> equipment = new List<EquipmentAsset>();
            [Tooltip("Przedmiot z tym ulepszeniem też to zrobi i traci użycie (Hak, Żarówka).")]
            public PartAsset upgradePart;

            public ExpeditionOptionDefinition ToDefinition()
            {
                return new ExpeditionOptionDefinition(id, label, hint, effect.ToEffect(),
                    DiceRequirement.Create(requirement, requirementValue), trait != null ? trait.Id : null, traitPips, minCrew,
                    needsMember, stress, expertOnly, equipment.ConvertAll(item => item != null ? item.Id : ""),
                    upgradePart != null ? upgradePart.Id : null);
            }
        }

        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [Tooltip("{name} zastępuje imię członka ekipy, którego dotyczy (ranny).")]
        [TextArea] [SerializeField] private string description = "";
        [SerializeField] private ExpeditionEventKind kind = ExpeditionEventKind.Random;
        [SerializeField] private ExpeditionEventCondition condition = ExpeditionEventCondition.Any;
        [SerializeField] private int weight = 1;
        [Tooltip("Dodatkowa waga za każdy poziom zagrożenia celu ponad niski.")]
        [SerializeField] private int weightPerThreat;
        [SerializeField] private List<OptionData> options = new List<OptionData>();

        public string Id => id;

        public ExpeditionEventDefinition ToDefinition()
        {
            var optionDefinitions = new List<ExpeditionOptionDefinition>();
            foreach (OptionData option in options)
                optionDefinitions.Add(option.ToDefinition());
            return new ExpeditionEventDefinition(id, displayName, description, kind, optionDefinitions, condition,
                weight, weightPerThreat);
        }
    }
}
