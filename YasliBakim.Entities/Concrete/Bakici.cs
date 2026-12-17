using YasliBakim.Entities.Enums;

namespace YasliBakim.Entities.Concrete;

/// <summary>
/// Yaşlıyı takip eden kişi: profesyonel bakıcı veya aile yakını (Yakın paneli kullanıcısı).
/// </summary>
public class Bakici : BaseEntity
{
    public string Ad { get; set; } = null!;
    public string Soyad { get; set; } = null!;
    public string Eposta { get; set; } = null!;
    public string Telefon { get; set; } = null!;
    public BakiciRolu Rol { get; set; }

    // Hafta 9: ntfy uygulamasında abone olunan konu adı. Boşsa yakına harici bildirim gönderilmez.
    // Konu adı tahmin edilemez olmalı (bilen herkes abone olabilir); bu yüzden kullanıcı kendisi belirler.
    public string? BildirimKonusu { get; set; }
    // Hafta 11: bu seviyenin altındaki olaylar için harici bildirim gönderilmez (panelde yine görünür). Acil buton her zaman gönderilir.
    public OlaySeviyesi EnAzBildirimSeviyesi { get; set; } = OlaySeviyesi.Yuksek;

    public ICollection<YasliBakici> Yaslilar { get; set; } = new List<YasliBakici>();
    public ICollection<Hatirlatma> OlusturduguHatirlatmalar { get; set; } = new List<Hatirlatma>();
    public ICollection<Olay> IlgilendigiOlaylar { get; set; } = new List<Olay>();
    public ICollection<AktiviteKaydi> KaydettigiAktiviteler { get; set; } = new List<AktiviteKaydi>();
    public ICollection<Bildirim> AldigiBildirimler { get; set; } = new List<Bildirim>();
}
