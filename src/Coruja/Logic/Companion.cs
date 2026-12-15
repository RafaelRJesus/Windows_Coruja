using System;
using System.Collections.Generic;
using System.Linq;

namespace Coruja.Logic
{
    /// <summary>Humor do dia: muda o ritmo e o tipo das animações sorteadas.</summary>
    public enum Mood
    {
        Animada = 0,      // mais ativa: pulinhos, asas, passeios
        Preguicosa = 1,   // mais bocejos e ninho, olhos mais baixos
        Curiosa = 2,      // olha mais em volta e passeia mais
    }

    /// <summary>Presentes que ela ganha com a amizade.</summary>
    public enum Accessory
    {
        None = 0,
        Bow = 1,       // laço
        Scarf = 2,     // cachecol
        Glasses = 3,   // óculos
        Crown = 4,     // coroa
    }

    public static class Companion
    {
        public static string Title(this Mood m) => m switch
        {
            Mood.Preguicosa => "preguiçosa",
            Mood.Curiosa => "curiosa",
            _ => "animada",
        };

        public static string Title(this Accessory a) => a switch
        {
            Accessory.Bow => "Laço",
            Accessory.Scarf => "Cachecol",
            Accessory.Glasses => "Óculos",
            Accessory.Crown => "Coroa",
            _ => "Nenhum",
        };

        /// <summary>Pontos de amizade necessários para cada presente.</summary>
        public static readonly (Accessory Item, int Points)[] Gifts =
        {
            (Accessory.Bow, 10), (Accessory.Scarf, 30), (Accessory.Glasses, 60), (Accessory.Crown, 100),
        };

        public static IEnumerable<Accessory> Unlocked(int points) =>
            Gifts.Where(g => points >= g.Points).Select(g => g.Item);

        /// <summary>Próximo presente e quantos pontos faltam (null = já ganhou todos).</summary>
        public static (Accessory Item, int Missing)? Next(int points)
        {
            foreach (var (item, needed) in Gifts)
                if (points < needed) return (item, needed - points);
            return null;
        }

        /// <summary>Presente liberado ao passar de "antes" para "depois" pontos (None = nenhum).</summary>
        public static Accessory NewGift(int before, int after)
        {
            foreach (var (item, needed) in Gifts)
                if (before < needed && after >= needed) return item;
            return Accessory.None;
        }
    }
}
