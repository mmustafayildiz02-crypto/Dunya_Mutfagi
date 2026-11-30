namespace DunyaMutfagi.Core
{
    /// <summary>Mutfak temalı güçlendiriciler (GDD 5).</summary>
    public enum SpecialKind
    {
        None,
        /// <summary>Aşçı Bıçağı — yatay 4'lüden; satırı temizler.</summary>
        KnifeHorizontal,
        /// <summary>Aşçı Bıçağı — dikey 4'lüden; sütunu temizler.</summary>
        KnifeVertical,
        /// <summary>Düdüklü Tencere — T/L şeklinden; 3×3 alanı patlatır.</summary>
        Pot,
        /// <summary>Aşçı Şapkası — 5'li düz sıradan; takas edildiği malzemenin tamamını toplar.</summary>
        Hat,
    }

    public static class SpecialKindExtensions
    {
        public static bool IsKnife(this SpecialKind k) => k == SpecialKind.KnifeHorizontal || k == SpecialKind.KnifeVertical;
    }
}
