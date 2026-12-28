using System.ComponentModel;

namespace ScpExpansion;

public sealed class Config
{
    [Description("Czy pokazywać graczom-SCP stały HUD z cooldownami (co sekundę nadpisuje inne hinty).")]
    public bool ShowHud { get; set; } = true;

    [Description("Ilu graczy najwyżej może zmienić się w SCP z pluginu na starcie rundy (0 = nikt).")]
    public int MaxScpsPerRound { get; set; } = 3;

    public Scp966Config Scp966 { get; set; } = new();

    public Scp076Config Scp076 { get; set; } = new();

    public Scp682Config Scp682 { get; set; } = new();

    public Scp073Config Scp073 { get; set; } = new();

    public Scp973Config Scp973 { get; set; } = new();

    public Scp1048Config Scp1048 { get; set; } = new();

    public Scp610Config Scp610 { get; set; } = new();

    public Scp835JpConfig Scp835Jp { get; set; } = new();

    public Scp294Config Scp294 { get; set; } = new();

    public Scp427Config Scp427 { get; set; } = new();

    public Scp1499Config Scp1499 { get; set; } = new();

    public Scp714Config Scp714 { get; set; } = new();

    public Scp420JConfig Scp420J { get; set; } = new();
}

public abstract class PlayableConfig
{
    [Description("Szansa w % na pojawienie się na starcie rundy, wymagana liczba graczy i zdrowie.")]
    public int SpawnChance { get; set; }

    public int MinPlayers { get; set; }

    public float MaxHealth { get; set; }
}

public sealed class Scp966Config : PlayableConfig
{
    public Scp966Config()
    {
        SpawnChance = 25;
        MinPlayers = 10;
        MaxHealth = 600f;
    }

    [Description("Czy pokazywać oryginalny model 3D. Wymaga Offline Mode i modów z folderu Klient u każdego gracza. false = zombie z gry.")]
    public bool UseModel { get; set; } = true;

    [Description("Aura: zasięg (m). Działa co sekundę na każdego człowieka w zasięgu, ale nie przez ściany.")]
    public float AuraRange { get; set; } = 5f;

    [Description("Obrażenia aury na sekundę przy zerowym i maksymalnym zmęczeniu ofiary.")]
    public float AuraMinDamage { get; set; } = 2f;

    public float AuraMaxDamage { get; set; } = 5f;

    [Description("Ile staminy aura zabiera na sekundę (1 = cały pasek).")]
    public float AuraStaminaDrain { get; set; } = 0.08f;

    [Description("Ile zmęczenia (0-100) aura dodaje na sekundę.")]
    public float AuraFatigue { get; set; } = 1.5f;

    [Description("Fala bezsenności: zasięg (m), cooldown (s), ile zmęczenia (0-100) dodaje. Ciężki pancerz zmniejsza ją o połowę.")]
    public float WaveRange { get; set; } = 12f;

    public float WaveCooldown { get; set; } = 25f;

    public float WaveFatigue { get; set; } = 35f;

    [Description("Spadek zmęczenia na sekundę.")]
    public float FatigueDecay { get; set; } = 0.6f;
}

public sealed class Scp076Config : PlayableConfig
{
    public Scp076Config()
    {
        SpawnChance = 15;
        MinPlayers = 15;
        MaxHealth = 1400f;
    }

    public float BladeDamage { get; set; } = 45f;

    public float RageDamage { get; set; } = 70f;

    [Description("Premia do szybkości w %.")]
    public byte BaseSpeedBoost { get; set; } = 10;

    public byte RageSpeedBoost { get; set; } = 30;

    [Description("Redukcja obrażeń w szale (1 = 0,5%).")]
    public byte RageDamageReduction { get; set; } = 40;

    [Description("Szał włącza się sam, gdy widzi człowieka w tym zasięgu (m).")]
    public float RageTriggerRange { get; set; } = 10f;

    public float RageDuration { get; set; } = 12f;

    public float RageCooldown { get; set; } = 35f;

    public float BreachCooldown { get; set; } = 20f;

    [Description("Ile razy odradza się w sarkofagu, po ilu sekundach i z jaką częścią zdrowia.")]
    public int Revives { get; set; } = 1;

    public float ReviveDelay { get; set; } = 60f;

    public float ReviveHealth { get; set; } = 0.6f;
}

public sealed class Scp427Config
{
    [Description("Przedmiot bazowy: Lantern (latarenka) albo Flashlight (latarka). Decyduje tylko o wyglądzie i ikonie.")]
    public ItemType BaseItem { get; set; } = ItemType.Lantern;

    [Description("Ile medalionów pojawia się w pojemnikach otwieranych kartą.")]
    public int Amount { get; set; } = 1;

    [Description("Ile HP na sekundę dodaje medalion. Dotyczy też SCP-427-1.")]
    public float Regeneration { get; set; } = 3f;

    [Description("Do ilu HP rośnie zdrowie człowieka. Po osiągnięciu tej wartości zmienia się w SCP-427-1.")]
    public float MutationHealth { get; set; } = 350f;

    [Description("Przy ilu HP SCP-427-1 umiera, a medalion wypada.")]
    public float FleshDeathHealth { get; set; } = 800f;

    [Description("Obrażenia ciosu SCP-427-1.")]
    public float FleshDamage { get; set; } = 40f;

    [Description("Model 3D nad medalionem leżącym na ziemi.")]
    public bool GroundMarker { get; set; } = true;

    [Description("Turkusowa poświata noszącego.")]
    public bool Glow { get; set; } = true;

    [Description("Grafiki 2D na ekranie, wielkość ich bloków i odstęp wierszy w %. Zmień, jeśli obraz jest za duży lub spłaszczony.")]
    public bool ShowPictures { get; set; } = true;

    public int PictureSize { get; set; } = 8;

    public int PictureLineHeight { get; set; } = 75;
}

public sealed class Scp682Config : PlayableConfig
{
    public Scp682Config()
    {
        SpawnChance = 10;
        MinPlayers = 18;
        MaxHealth = 4500f;
    }

    [Description("O ile % jest wolniejszy od SCP-939, na którego modelu bazuje.")]
    public byte Slowness { get; set; } = 20;

    [Description("Stała redukcja obrażeń z każdej broni, także specjalnej (0.15 = 15%). Adaptacja działa dodatkowo.")]
    public float WeaponResistance { get; set; } = 0.15f;

    [Description("Czy pokazywać oryginalny model 3D. Wymaga Offline Mode i modów z folderu Klient u każdego gracza. false = SCP-939 z gry.")]
    public bool UseModel { get; set; } = true;

    [Description("Wielkość nowego modelu od 0.3 do 1.5. 0.65 to ok. 1,4 m wysokości i 7,5 m długości z ogonem.")]
    public float AppearanceSize { get; set; } = 0.65f;

    [Description("Skala postaci SCP-939, która decyduje o trafieniach i kolizji. Powyżej ok. 1.2 może blokować się w drzwiach.")]
    public float ModelScale { get; set; } = 1.15f;

    [Description("Regeneracja na sekundę: zwykła oraz po 8 s bez obrażeń.")]
    public float Regeneration { get; set; } = 4f;

    public float RestRegeneration { get; set; } = 20f;

    [Description("Adaptacja: ile obrażeń danego typu daje pełną odporność i ile ona wynosi (0-1).")]
    public float DamageToAdapt { get; set; } = 1500f;

    public float MaxResistance { get; set; } = 0.6f;

    [Description("Mnożnik obrażeń ataku.")]
    public float DamageMultiplier { get; set; } = 1.25f;

    [Description("Raz na życie przeżywa śmiertelny cios z taką częścią zdrowia (0 = wyłączone).")]
    public float LastStandHealth { get; set; } = 0.25f;

    [Description("Szał [ALT]: czas, cooldown, premia do szybkości w %.")]
    public float RageDuration { get; set; } = 10f;

    public float RageCooldown { get; set; } = 45f;

    public byte RageSpeedBoost { get; set; } = 25;
}

public sealed class Scp073Config : PlayableConfig
{
    public Scp073Config()
    {
        SpawnChance = 15;
        MinPlayers = 8;
        MaxHealth = 200f;
    }

    [Description("Jaka część obrażeń wraca do atakującego i ile najwyżej naraz.")]
    public float ReflectMultiplier { get; set; } = 1f;

    public float MaxReflect { get; set; } = 150f;

    [Description("Cooldown pamięci fotograficznej [ALT].")]
    public float MemoryCooldown { get; set; } = 40f;
}

public sealed class Scp973Config : PlayableConfig
{
    public Scp973Config()
    {
        SpawnChance = 15;
        MinPlayers = 12;
        MaxHealth = 900f;
    }

    [Description("Z jakiej odległości (m) wykrywa biegnących.")]
    public float DetectRange { get; set; } = 35f;

    [Description("Próg szybkości w m/s jest losowany z tego zakresu po każdym pościgu. Chód to ok. 3.9, bieg ok. 5.4.")]
    public float MinThreshold { get; set; } = 4.2f;

    public float MaxThreshold { get; set; } = 5.2f;

    [Description("Premia do szybkości w %, gdy ktoś biegnie w zasięgu.")]
    public byte SpeedBoost { get; set; } = 40;

    [Description("Po ilu sekundach zwiększonej prędkości pasek jest pełny.")]
    public float BarFillTime { get; set; } = 12f;

    [Description("Zatrzymanie biegnącego [ALT, pełny pasek]: czas unieruchomienia (s).")]
    public float StopDuration { get; set; } = 4f;

    [Description("Obrażenia na sekundę przy dogonieniu i jak długo (s) ofiara pozostaje celem po zatrzymaniu lub teleporcie.")]
    public float ContactDamage { get; set; } = 35f;

    public float PreyWindow { get; set; } = 8f;
}

public sealed class Scp1048Config : PlayableConfig
{
    public Scp1048Config()
    {
        SpawnChance = 15;
        MinPlayers = 10;
        MaxHealth = 400f;
    }

    [Description("Skala ukrytego modelu gracza.")]
    public float ModelScale { get; set; } = 0.3f;

    [Description("Obrażenia ciosu oryginału.")]
    public float Damage { get; set; } = 40f;

    [Description("Cooldown tworzenia kopii z ciała [ALT] i ile kopii może żyć naraz.")]
    public float CopyCooldown { get; set; } = 25f;

    public int CopyLimit { get; set; } = 2;

    [Description("Mnożnik zdrowia i obrażeń kopii (0.5 = o 50% mniej).")]
    public float CopyStats { get; set; } = 0.5f;
}

public sealed class Scp610Config : PlayableConfig
{
    public Scp610Config()
    {
        SpawnChance = 15;
        MinPlayers = 12;
        MaxHealth = 550f;
    }

    [Description("Obrażenia ciosu i ile infekcji (0-100) dodaje.")]
    public float AttackDamage { get; set; } = 20f;

    public float AttackInfection { get; set; } = 25f;

    [Description("Wzrost infekcji na sekundę i mnożnik przy poparzeniu (ciepło przyspiesza rozwój).")]
    public float InfectionGrowth { get; set; } = 0.6f;

    public float HeatMultiplier { get; set; } = 3f;

    [Description("Zakorzenienie [ALT]: zasięg, infekcja na sekundę, regeneracja.")]
    public float RootRange { get; set; } = 5f;

    public float RootInfection { get; set; } = 4f;

    public float RootRegeneration { get; set; } = 15f;

    [Description("Ile zarażonych SCP-610 może żyć naraz. Powyżej limitu ofiara po prostu umiera.")]
    public int MaxInstances { get; set; } = 5;
}

public sealed class Scp835JpConfig : PlayableConfig
{
    public Scp835JpConfig()
    {
        SpawnChance = 15;
        MinPlayers = 12;
        MaxHealth = 500f;
    }

    [Description("Obrażenia noża w ciemności i w świetle.")]
    public float DarkDamage { get; set; } = 65f;

    public float LightDamage { get; set; } = 20f;

    [Description("Zaciemnienie całej placówki [ALT]: cooldown, czas trwania i mnożnik obrażeń w tym czasie.")]
    public float BlackoutCooldown { get; set; } = 60f;

    public float BlackoutTime { get; set; } = 10f;

    public float BlackoutDamageMultiplier { get; set; } = 1.5f;

    [Description("Teleport [PPM lub T], poza HCZ tylko podczas zaciemnienia: cooldown i przerwa (s) przed pierwszym ciosem po teleporcie.")]
    public float TeleportInterval { get; set; } = 5f;

    public float StrikeDelay { get; set; } = 2f;
}

public sealed class Scp294Config
{
    [Description("Czy automat pojawia się w LCZ na starcie rundy.")]
    public bool Enabled { get; set; } = true;

    [Description("Liczba napojów, po której przestaje działać, i czas uzupełniania (s).")]
    public int Uses { get; set; } = 50;

    public float RestockTime { get; set; } = 300f;

    [Description("Ile sekund gracz musi odczekać między napojami.")]
    public float PlayerCooldown { get; set; } = 15f;
}

public sealed class Scp1499Config
{
    [Description("Przedmiot bazowy. Musi być przedmiotem używanym (np. SCP268, SCP500, Painkillers, Adrenaline).")]
    public ItemType BaseItem { get; set; } = ItemType.SCP268;

    [Description("Ile sztuk w pojemnikach otwieranych kartą.")]
    public int Amount { get; set; } = 1;

    [Description("Po ilu sekundach istoty SCP-1499-1 zauważają noszącego, ich szybkość i obrażenia na sekundę.")]
    public float EntitiesAttackAfter { get; set; } = 15f;

    public float EntitySpeed { get; set; } = 3.3f;

    public float EntityDamage { get; set; } = 25f;

    [Description("Cooldown po zdjęciu maski.")]
    public float Cooldown { get; set; } = 40f;
}

public sealed class Scp714Config
{
    [Description("Przedmiot bazowy. Musi być przedmiotem używanym (np. SCP268, SCP500, Painkillers, Adrenaline).")]
    public ItemType BaseItem { get; set; } = ItemType.SCP500;

    [Description("Ile sztuk w pojemnikach otwieranych kartą.")]
    public int Amount { get; set; } = 1;

    [Description("Spowolnienie w % podczas noszenia.")]
    public byte Slowness { get; set; } = 20;

    [Description("Po ilu sekundach ciągłego noszenia pojawia się senność, a po ilu gracz zasypia.")]
    public float DrowsyAt { get; set; } = 90f;

    public float SleepAt { get; set; } = 150f;

    [Description("Jaka część wpływu mentalnego nadal działa (0-1).")]
    public float MentalEffect { get; set; } = 0.2f;
}

public sealed class Scp420JConfig
{
    [Description("Przedmiot bazowy. Musi być przedmiotem używanym (np. SCP268, SCP500, Painkillers, Adrenaline).")]
    public ItemType BaseItem { get; set; } = ItemType.Painkillers;

    [Description("Ile sztuk w pojemnikach otwieranych kartą.")]
    public int Amount { get; set; } = 2;

    [Description("Czas działania (s).")]
    public float Duration { get; set; } = 25f;
}
