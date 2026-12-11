using CoFarmer.Entities;
using CoFarmer.Interfaces;

namespace CoFarmer.Services;

public class AgronomyRuleService : IAgronomyRuleService
{
    public int CalculateDaysAfterPlanting(DateOnly plantedDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return Math.Max(0, today.DayNumber - plantedDate.DayNumber);
    }

    public string GetCurrentGrowthStage(CropType cropType, int daysAfterPlanting)
    {
        return cropType switch
        {
            CropType.PepayaCalifornia => daysAfterPlanting switch
            {
                < 30 => "Adaptasi Akar (0–29 HST)",
                < 90 => "Fase Vegetatif (30–89 HST)",
                < 210 => "Fase Generatif & Pembungaan (90–209 HST)",
                _ => "Fase Produksi Panen (>= 210 HST)"
            },
            CropType.KakaoMerah => daysAfterPlanting switch
            {
                < 365 => "Tanaman Belum Menghasilkan - Tahun Ke-1",
                < 730 => "Tanaman Belum Menghasilkan - Tahun Ke-2",
                _ => "Tanaman Menghasilkan (Produktif)"
            },
            CropType.Padi => daysAfterPlanting switch
            {
                < 35 => "Fase Vegetatif & Anakan (0–34 HST)",
                < 65 => "Fase Primordia & Bunting (35–64 HST)",
                < 95 => "Fase Pengisian Bulir (65–94 HST)",
                _ => "Fase Masak Panen (>= 95 HST)"
            },
            _ => $"{daysAfterPlanting} HST"
        };
    }

    public DateOnly EstimateFirstHarvestDate(CropType cropType, DateOnly plantedDate)
    {
        return cropType switch
        {
            CropType.PepayaCalifornia => plantedDate.AddDays(210), // ±7 bulan
            CropType.KakaoMerah => plantedDate.AddDays(900),       // ±2,5 tahun
            CropType.Padi => plantedDate.AddDays(105),             // ±105 hari
            _ => plantedDate.AddDays(90)
        };
    }

    public List<MaintenanceSchedule> GenerateBaselineSchedules(FarmProject project)
    {
        // Pukul 00:00 UTC = 07:00 WIB
        static DateTime ToUtcMorning(DateOnly date) =>
            date.ToDateTime(new TimeOnly(0, 0), DateTimeKind.Utc);

        var schedules = new List<MaintenanceSchedule>();

        switch (project.CropType)
        {
            case CropType.PepayaCalifornia:
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Fertilizing,
                    Title = "Pupuk Kocor Awal NPK 16-16-16 + Asam Humat",
                    Description = "Dosis 30-50 gr/pohon dikocor melingkar di piringan akar (15 HST).",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(15))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Spraying,
                    Title = "Cek & Semprot Preventif Jamur Pangkal Batang",
                    Description = "Semprot preventif Mankozeb/Dimetomorf (32 gr/tangki 16L) fokus pangkal batang.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(30))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Maintenance,
                    Title = "Seleksi Bunga Hermaprodit & Penjarangan Bakal Buah",
                    Description = "Pertahankan bunga lonjong sempurna; sisakan 1 bakal buah terbaik per ketiak.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(85))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Fertilizing,
                    Title = "Transisi Pupuk Generatif Tinggi Kalium + Boron",
                    Description = "Aplikasi NPK Tinggi Kalium (150 gr/pohon) + Boron dengan metode tugal sisi atas lereng.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(90))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Harvest,
                    Title = "Estimasi Panen Perdana Pepaya California",
                    Description = "Petik buah dengan 1-2 garis semburat kuning, tiriskan getah posisi tangkai di bawah.",
                    ScheduledDate = ToUtcMorning(EstimateFirstHarvestDate(CropType.PepayaCalifornia, project.PlantedDate))
                });
                break;

            case CropType.KakaoMerah:
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Fertilizing,
                    Title = "Pemupukan Kerangka Tajuk Kakao (NPK + Dolomit)",
                    Description = "Tabur/tugal melingkar sejauh 40 cm dari batang untuk pembentukan cabang utama.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(30))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Maintenance,
                    Title = "Pemangkasan Bentuk & Sanitasi Tunas Air Kakao",
                    Description = "Buang tunas air dan atur percabangan jorket agar sirkulasi udara lembab terjaga.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(90))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Spraying,
                    Title = "Semprot Preventif Busuk Buah & Kanker Batang",
                    Description = "Aplikasi fungisida kontak pada batang dan daun muda saat kelembaban tinggi.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(60))
                });
                break;

            case CropType.Padi:
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Fertilizing,
                    Title = "Pemupukan Susulan I Padi (Urea + NPK)",
                    Description = "Aplikasi fase anakan aktif pada 14 HST.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(14))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Fertilizing,
                    Title = "Pemupukan Susulan II Padi (Fase Primordia)",
                    Description = "Aplikasi pupuk susulan kedua menjelang bunting pada 35 HST.",
                    ScheduledDate = ToUtcMorning(project.PlantedDate.AddDays(35))
                });
                schedules.Add(new MaintenanceSchedule
                {
                    ProjectId = project.Id,
                    Category = ScheduleCategory.Harvest,
                    Title = "Estimasi Panen Padi",
                    Description = "Panen saat 90-95% bulir malai telah menguning merata.",
                    ScheduledDate = ToUtcMorning(EstimateFirstHarvestDate(CropType.Padi, project.PlantedDate))
                });
                break;
        }

        return schedules;
    }
}