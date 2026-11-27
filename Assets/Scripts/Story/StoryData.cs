using System.Collections.Generic;
using UnityEngine;

/// <summary>Satu panel storyboard.</summary>
public class StoryPanel
{
    public string chapter;     // judul bab (opsional, tampil di atas)
    public string text;        // teks yang diketik pelan-pelan
    public Color tint;         // warna latar dummy
    public string artName;     // nama sprite di Resources/Story/ (mis. prologue_1). Kosong/tidak ada = placeholder
    public string artHint;     // deskripsi ilustrasi yang tampil di placeholder
}

/// <summary>
/// Isi cerita. Tokoh "Dorian Vale" adalah karakter fiksi (terinspirasi dari arketipe miliarder teknologi/roket).
/// GANTI ILUSTRASI: taruh sprite di Assets/Resources/Story/ dengan nama sesuai artName (mis. prologue_1.png,
/// Texture Type = Sprite). Tidak perlu mengubah kode.
/// </summary>
public static class StoryData
{
    static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

    public static StoryPanel[] Get(string id)
    {
        return id == "expansion" ? Expansion() : Prologue();
    }

    static StoryPanel[] Prologue()
    {
        return new StoryPanel[]
        {
            new StoryPanel { chapter = "PROLOG", tint = C(0.05f, 0.08f, 0.2f), artName = "prologue_1",
                artHint = "Kota futuristik gemerlap di malam hari",
                text = "Tahun 2187.\nManusia hidup dalam kemudahan: belanja sekali klik, kemasan sekali pakai, mesin yang tak pernah berhenti berputar. Tak seorang pun bertanya ke mana semuanya pergi setelah dibuang." },

            new StoryPanel { tint = C(0.2f, 0.14f, 0.08f), artName = "prologue_2",
                artHint = "Gunungan sampah lebih tinggi dari gedung di tepi kota",
                text = "Setiap tahun, miliaran ton sampah menumpuk. Di tepi kota, gunungan plastik tumbuh lebih tinggi dari gedung pencakar langit. Di lautan, arus membawa pulau-pulau sampah yang tak lagi bisa dihitung." },

            new StoryPanel { tint = C(0.15f, 0.15f, 0.12f), artName = "prologue_3",
                artHint = "Ilmuwan memandang layar peringatan, pabrik tetap menyala",
                text = "Para ilmuwan sudah lama memperingatkan. Namun pabrik tetap menyala dan tong sampah tetap penuh. Sampai suatu pagi, langit tak lagi berwarna biru." },

            new StoryPanel { tint = C(0.22f, 0.18f, 0.1f), artName = "prologue_4",
                artHint = "Bumi dilihat dari angkasa, diselimuti kabut cokelat",
                text = "Hujan turun membawa serpihan mikroplastik. Sungai berubah kelabu. Udara terasa berat. Bumi, satu-satunya rumah manusia, perlahan tercekik oleh kebiasaannya sendiri." },

            new StoryPanel { tint = C(0.05f, 0.15f, 0.25f), artName = "prologue_5",
                artHint = "Hanggar markas: kapal induk dan barisan drone pembersih",
                text = "Di tengah keputusasaan itu, Badan Pemulihan Bumi mengaktifkan rencana terakhir: armada SCHWEEPER. Sebuah kapal induk dengan pasukan drone pembersih." },

            new StoryPanel { tint = C(0.04f, 0.2f, 0.3f), artName = "prologue_6",
                artHint = "Kapal induk meluncur meninggalkan hanggar menuju orbit",
                text = "Kau adalah kaptennya. Misi pertamamu sederhana namun menentukan: bersihkan Bumi, mulai dari orbit terdekat.\n\nBersiaplah, Kapten." },
        };
    }

    static StoryPanel[] Expansion()
    {
        return new StoryPanel[]
        {
            new StoryPanel { chapter = "BAB 1: SOLUSI YANG TERLALU MUDAH", tint = C(0.08f, 0.12f, 0.2f), artName = "expansion_1",
                artHint = "Bumi sedikit lebih bersih, tapi truk sampah antre tanpa ujung",
                text = "Bumi mulai pulih, sedikit demi sedikit. Namun sampah baru datang jauh lebih cepat daripada yang sanggup diangkut oleh Schweeper." },

            new StoryPanel { tint = C(0.15f, 0.08f, 0.2f), artName = "expansion_2",
                artHint = "Pria berjas di panggung siaran dunia, layar raksasa di belakangnya",
                text = "Di tengah krisis itu, seorang miliarder naik ke panggung siaran dunia. Dorian Vale, pendiri Valeon Orbital, perusahaan roket paling berpengaruh dekade ini." },

            new StoryPanel { tint = C(0.2f, 0.1f, 0.1f), artName = "expansion_3",
                artHint = "Close-up Dorian Vale, di layar tertulis 'PROYEK LANGIT BERSIH'",
                text = "\u201CRuang angkasa itu tak terbatas,\u201D katanya. \u201CKenapa kita menumpuk sampah di rumah sendiri, kalau ada ruang kosong tak bertepi di atas sana?\u201D\nIa menamainya: Proyek LANGIT BERSIH." },

            new StoryPanel { tint = C(0.05f, 0.15f, 0.25f), artName = "expansion_4",
                artHint = "Ratusan roket kargo meluncur dari landasan, orang-orang bersorak",
                text = "Dunia bersorak. Setiap hari ratusan roket kargo meluncur membawa jutaan ton sampah menembus atmosfer. Dari kejauhan, Bumi tampak bersih dan biru kembali." },

            new StoryPanel { tint = C(0.18f, 0.12f, 0.05f), artName = "expansion_5",
                artHint = "Orbit Bumi, Bulan, dan Mars dipenuhi gunungan puing dan kontainer",
                text = "Tapi sampah tidak pernah benar-benar hilang. Ia hanya berpindah. Orbit Bumi, permukaan Bulan, hingga koloni di Mars mulai tertimbun limbah. Tabrakan beruntun mengubah ruang hampa menjadi ladang puing." },

            new StoryPanel { tint = C(0.2f, 0.05f, 0.05f), artName = "expansion_6",
                artHint = "Layar darurat menampilkan peta tata surya dengan titik merah",
                text = "Laporan darurat berdatangan dari seluruh tata surya. Masalahnya bukan lagi hanya di Bumi. Schweeper ditugaskan ke setiap planet yang tercemar." },

            new StoryPanel { tint = C(0.03f, 0.03f, 0.12f), artName = "expansion_7",
                artHint = "Tata surya terbentang di depan kapal induk",
                text = "Pilih tujuanmu, Kapten.\nGalaksi menunggu untuk dibersihkan." },
        };
    }
}
