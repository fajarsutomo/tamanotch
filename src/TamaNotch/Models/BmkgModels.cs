using System;
using System.Collections.Generic;
using System.Globalization;

namespace TamaNotch.Models;

public class BmkgRegionItem
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public override string ToString() => Name;
}

public class BmkgLocationSearchResult
{
    public string Adm4Code { get; set; } = string.Empty;
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public string RegencyCode { get; set; } = string.Empty;
    public string RegencyName { get; set; } = string.Empty;
    public string DistrictCode { get; set; } = string.Empty;
    public string DistrictName { get; set; } = string.Empty;
    public string VillageName { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Timezone { get; set; } = 7.0;

    public string DisplayTitle => !string.IsNullOrWhiteSpace(VillageName) && !string.IsNullOrWhiteSpace(DistrictName)
        ? $"{VillageName}, Kec. {DistrictName}"
        : (!string.IsNullOrWhiteSpace(DistrictName) ? $"Kec. {DistrictName}" : RegencyName);

    public string DisplaySubtitle => $"{RegencyName} • {ProvinceName} ({Adm4Code})";

    public string FullLabel => $"{DisplayTitle} — {RegencyName}, {ProvinceName}";
}

public class BmkgWeatherForecastItem
{
    // Ikon cuaca: Google Material Icons gaya Filled dari MUI (kanvas 24x24); gambar dengan Fill, bukan Stroke.
    public const string SunGeometry = "F1 m6.76 4.84-1.8-1.79-1.41 1.41 1.79 1.79zM4 10.5H1v2h3zm9-9.95h-2V3.5h2zm7.45 3.91-1.41-1.41-1.79 1.79 1.41 1.41zm-3.21 13.7 1.79 1.8 1.41-1.41-1.8-1.79zM20 10.5v2h3v-2zm-8-5c-3.31 0-6 2.69-6 6s2.69 6 6 6 6-2.69 6-6-2.69-6-6-6m-1 16.95h2V19.5h-2zm-7.45-3.91 1.41 1.41 1.79-1.8-1.41-1.41z"; // MUI WbSunny
    public const string MoonGeometry = "F1 M12.34 2.02C6.59 1.82 2 6.42 2 12c0 5.52 4.48 10 10 10 3.71 0 6.93-2.02 8.66-5.02-7.51-.25-12.09-8.43-8.32-14.96"; // MUI Bedtime
    public const string PartlyCloudyGeometry = "F1 M19.35 10.04C18.67 6.59 15.64 4 12 4 9.11 4 6.61 5.64 5.36 8.04 2.35 8.36 0 10.9 0 14c0 3.31 2.69 6 6 6h13c2.76 0 5-2.24 5-5 0-2.64-2.05-4.78-4.65-4.96M19 18H6c-2.21 0-4-1.79-4-4s1.79-4 4-4 4 1.79 4 4h2c0-2.76-1.86-5.08-4.4-5.78C8.61 6.88 10.2 6 12 6c3.03 0 5.5 2.47 5.5 5.5v.5H19c1.65 0 3 1.35 3 3s-1.35 3-3 3"; // MUI FilterDrama
    public const string CloudGeometry = "F1 M19.35 10.04C18.67 6.59 15.64 4 12 4 9.11 4 6.6 5.64 5.35 8.04 2.34 8.36 0 10.91 0 14c0 3.31 2.69 6 6 6h13c2.76 0 5-2.24 5-5 0-2.64-2.05-4.78-4.65-4.96"; // MUI Cloud
    public const string RainGeometry = "F1 m13.127 14.56 1.43-1.43 6.44 6.443L19.57 21zm4.293-5.73 2.86-2.86c-3.95-3.95-10.35-3.96-14.3-.02 3.93-1.3 8.31-.25 11.44 2.88M5.95 5.98c-3.94 3.95-3.93 10.35.02 14.3l2.86-2.86C5.7 14.29 4.65 9.91 5.95 5.98m.02-.02-.01.01c-.38 3.01 1.17 6.88 4.3 10.02l5.73-5.73c-3.13-3.13-7.01-4.68-10.02-4.3"; // MUI BeachAccess
    public const string ThunderGeometry = "F1 M17.92 7.02C17.45 4.18 14.97 2 12 2 9.82 2 7.83 3.18 6.78 5.06 4.09 5.41 2 7.74 2 10.5 2 13.53 4.47 16 7.5 16h10c2.48 0 4.5-2.02 4.5-4.5 0-2.34-1.79-4.27-4.08-4.48M14.8 17l-2.9 3.32 2 1L11.55 24h2.65l2.9-3.32-2-1L17.45 17zm-6 0-2.9 3.32 2 1L5.55 24H8.2l2.9-3.32-2-1L11.45 17z"; // MUI Thunderstorm
    public const string FogGeometry = "F1 M17.92 7.02C17.45 4.18 14.97 2 12 2 9.82 2 7.83 3.18 6.78 5.06 4.09 5.41 2 7.74 2 10.5 2 13.53 4.47 16 7.5 16h10c2.48 0 4.5-2.02 4.5-4.5 0-2.34-1.79-4.27-4.08-4.48m.08 9.99c.55 0 1 .45 1 1s-.45 1-1 1-1-.45-1-1 .45-1 1-1m-11 3c.55 0 1 .45 1 1s-.45 1-1 1-1-.45-1-1 .45-1 1-1m-1-3h9c.55 0 1 .45 1 1s-.45 1-1 1H6c-.55 0-1-.45-1-1s.45-1 1-1m4 3h7c.55 0 1 .45 1 1s-.45 1-1 1h-7c-.55 0-1-.45-1-1s.45-1 1-1"; // MUI Foggy

    public DateTime LocalDateTime { get; set; }
    public DateTime UtcDateTime { get; set; }
    public int TemperatureC { get; set; }
    public int HumidityPercent { get; set; }
    public int WeatherCode { get; set; }
    public string WeatherDesc { get; set; } = "Cerah Berawan";
    public string WeatherDescEn { get; set; } = "Partly Cloudy";
    public double WindSpeedKmh { get; set; }
    public string WindDirectionCode { get; set; } = "N";
    public int WindDirectionDeg { get; set; }
    public int CloudCoverPercent { get; set; }
    public double PrecipitationMm { get; set; }
    public string VisibilityText { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    public bool IsCurrentSlot { get; set; }

    public string TimeLabel => LocalDateTime.ToString("HH:mm");

    public string DayLabel
    {
        get
        {
            var today = DateTime.Today;
            if (LocalDateTime.Date == today) return "Hari Ini";
            if (LocalDateTime.Date == today.AddDays(1)) return "Besok";
            if (LocalDateTime.Date == today.AddDays(2)) return "Lusa";
            return LocalDateTime.ToString("ddd, dd MMM", new CultureInfo("id-ID"));
        }
    }

    public string FullTimeLabel => $"{DayLabel} • {TimeLabel}";
    public string TemperatureFormatted => $"{TemperatureC}°C";
    public string HumidityFormatted => $"{HumidityPercent}%";
    public string WindSpeedFormatted => $"{WindSpeedKmh:0.#} km/j";
    public string PrecipitationFormatted => $"{PrecipitationMm:0.#} mm";
    public string CloudCoverFormatted => $"{CloudCoverPercent}%";

    public string WindDirectionLabel => WindDirectionCode?.ToUpperInvariant() switch
    {
        "N" => "Utara",
        "NE" => "Timur Laut",
        "E" => "Timur",
        "SE" => "Tenggara",
        "S" => "Selatan",
        "SW" => "Barat Daya",
        "W" => "Barat",
        "NW" => "Barat Laut",
        _ => string.IsNullOrWhiteSpace(WindDirectionCode) ? "-" : WindDirectionCode
    };

    public string WeatherEmoji => GetWeatherEmoji(WeatherCode, WeatherDesc, LocalDateTime.Hour);
    public string WeatherIconGeometry => GetWeatherIconGeometry(WeatherCode, WeatherDesc, LocalDateTime.Hour);
    public string WeatherIconColor => GetWeatherIconColor(WeatherCode, WeatherDesc, LocalDateTime.Hour);

    public bool IsExtremeWeather =>
        WeatherCode >= 63 ||
        WeatherDesc.Contains("Lebat", StringComparison.OrdinalIgnoreCase) ||
        WeatherDesc.Contains("Petir", StringComparison.OrdinalIgnoreCase) ||
        WeatherDesc.Contains("Ekstrem", StringComparison.OrdinalIgnoreCase) ||
        WeatherDesc.Contains("Badai", StringComparison.OrdinalIgnoreCase);

    public static string GetWeatherEmoji(int code, string? desc, int localHour)
    {
        bool isNight = localHour < 6 || localHour >= 18;
        var d = desc ?? string.Empty;

        if (code == 95 || code == 97 || d.Contains("Petir", StringComparison.OrdinalIgnoreCase))
            return "⛈";
        if (code == 63 || d.Contains("Hujan Lebat", StringComparison.OrdinalIgnoreCase))
            return "🌧";
        if (code == 61 || d.Contains("Hujan Sedang", StringComparison.OrdinalIgnoreCase))
            return "🌧";
        if (code == 60 || d.Contains("Hujan Ringan", StringComparison.OrdinalIgnoreCase) || d.Contains("Hujan Lokal", StringComparison.OrdinalIgnoreCase))
            return "🌦";
        if (d.Contains("Hujan", StringComparison.OrdinalIgnoreCase))
            return "🌧";
        if (code == 45 || code == 10 || d.Contains("Kabut", StringComparison.OrdinalIgnoreCase) || d.Contains("Asap", StringComparison.OrdinalIgnoreCase) || d.Contains("Udara Kabur", StringComparison.OrdinalIgnoreCase))
            return "🌫";
        if (code == 4 || d.Contains("Berawan Tebal", StringComparison.OrdinalIgnoreCase))
            return "☁";
        if (code == 3 || d.Equals("Berawan", StringComparison.OrdinalIgnoreCase))
            return "☁";
        if (code == 2 || d.Contains("Cerah Berawan", StringComparison.OrdinalIgnoreCase))
            return isNight ? "☁" : "⛅";
        if (code == 1 || code == 0 || d.Contains("Cerah", StringComparison.OrdinalIgnoreCase))
            return isNight ? "🌙" : "☀";

        return isNight ? "🌙" : "🌤";
    }

    public static string GetWeatherIconGeometry(int code, string? desc, int localHour)
    {
        bool isNight = localHour < 6 || localHour >= 18;
        var d = desc ?? string.Empty;

        if (code == 95 || code == 97 || d.Contains("Petir", StringComparison.OrdinalIgnoreCase))
            return ThunderGeometry;
        if (code >= 60 || d.Contains("Hujan", StringComparison.OrdinalIgnoreCase))
            return RainGeometry;
        if (code == 45 || code == 10 || d.Contains("Kabut", StringComparison.OrdinalIgnoreCase) || d.Contains("Asap", StringComparison.OrdinalIgnoreCase) || d.Contains("Udara Kabur", StringComparison.OrdinalIgnoreCase))
            return FogGeometry;
        if (code == 4 || code == 3 || d.Contains("Berawan Tebal", StringComparison.OrdinalIgnoreCase) || d.Equals("Berawan", StringComparison.OrdinalIgnoreCase))
            return CloudGeometry;
        if (code == 2 || d.Contains("Cerah Berawan", StringComparison.OrdinalIgnoreCase))
            return isNight ? CloudGeometry : PartlyCloudyGeometry;
        if (code == 1 || code == 0 || d.Contains("Cerah", StringComparison.OrdinalIgnoreCase))
            return isNight ? MoonGeometry : SunGeometry;

        return isNight ? MoonGeometry : PartlyCloudyGeometry;
    }

    public static string GetWeatherIconColor(int code, string? desc, int localHour)
    {
        bool isNight = localHour < 6 || localHour >= 18;
        var d = desc ?? string.Empty;

        if (code == 95 || code == 97 || d.Contains("Petir", StringComparison.OrdinalIgnoreCase))
            return "#FBBF24"; // Bright Amber Gold Lightning
        if (code >= 60 || d.Contains("Hujan", StringComparison.OrdinalIgnoreCase))
            return "#38BDF8"; // Bright Electric Sky Blue Rain
        if (code == 45 || code == 10 || d.Contains("Kabut", StringComparison.OrdinalIgnoreCase) || d.Contains("Asap", StringComparison.OrdinalIgnoreCase) || d.Contains("Udara Kabur", StringComparison.OrdinalIgnoreCase))
            return "#A5B4FC"; // Bright Periwinkle Mist
        if (code == 4 || code == 3 || d.Contains("Berawan Tebal", StringComparison.OrdinalIgnoreCase) || d.Equals("Berawan", StringComparison.OrdinalIgnoreCase))
            return "#BAE6FD"; // Bright Ice Sky Cloud
        if (code == 2 || d.Contains("Cerah Berawan", StringComparison.OrdinalIgnoreCase))
            return isNight ? "#93C5FD" : "#7DD3FC"; // Bright Sky Blue
        if (code == 1 || code == 0 || d.Contains("Cerah", StringComparison.OrdinalIgnoreCase))
            return isNight ? "#FDE047" : "#FFD43B"; // Bright Moon Yellow / Sun Gold

        return isNight ? "#FDE047" : "#FFD43B";
    }
}

public class BmkgWeatherDayGroup
{
    public DateTime Date { get; set; }
    public string DayTitle { get; set; } = string.Empty;
    public string ShortDayTitle { get; set; } = string.Empty;
    public int MinTempC { get; set; }
    public int MaxTempC { get; set; }
    public string DominantWeatherEmoji { get; set; } = "🌤";
    public string DominantWeatherIconGeometry { get; set; } = BmkgWeatherForecastItem.PartlyCloudyGeometry;
    public string DominantWeatherIconColor { get; set; } = "#FFD43B";
    public string DominantWeatherDesc { get; set; } = "Cerah Berawan";
    public List<BmkgWeatherForecastItem> Items { get; set; } = new();

    public string TempRangeFormatted => $"{MinTempC}° – {MaxTempC}°C";
}

public class BmkgWeatherData
{
    public string Adm4Code { get; set; } = string.Empty;
    public string Province { get; set; } = string.Empty;
    public string CityName { get; set; } = string.Empty;
    public string DistrictName { get; set; } = string.Empty;
    public string VillageName { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string TimezoneName { get; set; } = "Asia/Jakarta";
    public DateTime LastUpdated { get; set; } = DateTime.Now;
    public BmkgWeatherForecastItem? CurrentWeather { get; set; }
    public int TodayMinTempC { get; set; }
    public int TodayMaxTempC { get; set; }
    public List<BmkgWeatherForecastItem> Forecasts { get; set; } = new();
    public List<BmkgWeatherDayGroup> DayGroups { get; set; } = new();

    public double TimezoneOffsetHours
    {
        get
        {
            if (TimezoneName.Contains("Jayapura", StringComparison.OrdinalIgnoreCase)) return 9.0;
            if (TimezoneName.Contains("Makassar", StringComparison.OrdinalIgnoreCase) ||
                TimezoneName.Contains("Pontianak", StringComparison.OrdinalIgnoreCase) == false && Longitude >= 114.5 && Longitude < 130.0) return 8.0;
            return 7.0;
        }
    }

    public string ShortCityLabel
    {
        get
        {
            string cleanCity = string.IsNullOrWhiteSpace(CityName) ? "Jakarta" : CityName
                .Replace("Kota Administrasi ", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Kabupaten Administrasi ", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Kota Adm. ", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Kab. Adm. ", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Kota ", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Kabupaten ", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Kab. ", "", StringComparison.OrdinalIgnoreCase)
                .Trim();

            if (!string.IsNullOrWhiteSpace(VillageName) &&
                !VillageName.Equals(cleanCity, StringComparison.OrdinalIgnoreCase))
            {
                return $"{VillageName}, {cleanCity}";
            }

            if (!string.IsNullOrWhiteSpace(DistrictName) &&
                !DistrictName.Equals(cleanCity, StringComparison.OrdinalIgnoreCase))
            {
                return $"{DistrictName}, {cleanCity}";
            }

            return cleanCity;
        }
    }

    public string CompactCityLabel
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(VillageName))
                return VillageName;
            if (!string.IsNullOrWhiteSpace(DistrictName))
                return DistrictName;
            return ShortCityLabel;
        }
    }

    public string FullLocationSubtitle
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(VillageName)) parts.Add($"Kel./Desa {VillageName}");
            if (!string.IsNullOrWhiteSpace(DistrictName)) parts.Add($"Kec. {DistrictName}");
            if (!string.IsNullOrWhiteSpace(CityName)) parts.Add(CityName);
            if (!string.IsNullOrWhiteSpace(Province)) parts.Add(Province);
            return parts.Count > 0 ? string.Join(" • ", parts) : "Indonesia";
        }
    }

    public string TodayTempRangeFormatted => $"{TodayMinTempC}° – {TodayMaxTempC}°C";
    public string LastUpdatedFormatted => LastUpdated.ToString("HH:mm");
}

public class BmkgEarthquakeItem
{
    public string Id { get; set; } = string.Empty;
    public string Tanggal { get; set; } = string.Empty;
    public string Jam { get; set; } = string.Empty;
    public DateTimeOffset? EventDateTime { get; set; }
    public string Coordinates { get; set; } = string.Empty;
    public string Lintang { get; set; } = string.Empty;
    public string Bujur { get; set; } = string.Empty;
    public string Magnitude { get; set; } = "0.0";
    public double MagnitudeValue { get; set; }
    public string Kedalaman { get; set; } = string.Empty;
    public string Wilayah { get; set; } = string.Empty;
    public string Potensi { get; set; } = string.Empty;
    public string Dirasakan { get; set; } = string.Empty;
    public string ShakemapFileName { get; set; } = string.Empty;
    public string Category { get; set; } = "Terkini"; // "AutoGempa", "Terkini", "Dirasakan"

    public bool HasDirasakan => !string.IsNullOrWhiteSpace(Dirasakan) && Dirasakan.Trim() != "-";
    public bool HasPotensi => !string.IsNullOrWhiteSpace(Potensi) && Potensi.Trim() != "-";
    public bool HasShakemap => !string.IsNullOrWhiteSpace(ShakemapFileName);

    // Gambar dilayani host statis; alamat lama di data.bmkg.go.id kini dialihkan ke halaman web.
    public string ShakemapUrl => HasShakemap
        ? $"https://static.bmkg.go.id/{ShakemapFileName.Trim()}"
        : string.Empty;

    public string GoogleMapsUrl => !string.IsNullOrWhiteSpace(Coordinates)
        ? $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(Coordinates.Trim())}"
        : "https://inatews.bmkg.go.id";

    public string MagnitudeFormatted => $"M {Magnitude}";
    public string DateTimeSummary => $"{Tanggal} • {Jam}";
    public string CoordinateSummary => $"{Lintang}, {Bujur}";

    public string TimeAgoLabel
    {
        get
        {
            if (!EventDateTime.HasValue) return Jam;
            var diff = DateTimeOffset.UtcNow - EventDateTime.Value.ToUniversalTime();
            if (diff.TotalMinutes < 1) return "Baru saja";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} mnt lalu";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} jam {(int)(diff.TotalMinutes % 60)} mnt lalu";
            return $"{(int)diff.TotalDays} hari lalu";
        }
    }

    public bool IsPotentialTsunami =>
        !string.IsNullOrWhiteSpace(Potensi) &&
        Potensi.Contains("tsunami", StringComparison.OrdinalIgnoreCase) &&
        !Potensi.Contains("Tidak berpotensi", StringComparison.OrdinalIgnoreCase);

    public string MagnitudeBadgeBackground
    {
        get
        {
            if (MagnitudeValue >= 6.0) return "#3B1219";
            if (MagnitudeValue >= 5.0) return "#362210";
            return "#142B1E";
        }
    }

    public string MagnitudeBadgeBorder
    {
        get
        {
            if (MagnitudeValue >= 6.0) return "#FF4D6D";
            if (MagnitudeValue >= 5.0) return "#FF9F1C";
            return "#30D158";
        }
    }

    public string MagnitudeBadgeForeground
    {
        get
        {
            if (MagnitudeValue >= 6.0) return "#FF758F";
            if (MagnitudeValue >= 5.0) return "#FFB74D";
            return "#4CD964";
        }
    }

    public string PotensiOrDirasakanSummary
    {
        get
        {
            if (HasDirasakan && HasPotensi)
                return $"{Potensi} • Dirasakan (MMI): {Dirasakan}";
            if (HasDirasakan)
                return $"Dirasakan (MMI): {Dirasakan}";
            if (HasPotensi)
                return Potensi;
            return "Data Gempabumi BMKG";
        }
    }
}

public class BmkgNotificationEvent
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string MagnitudeBadge { get; set; } = string.Empty;
    public string Wilayah { get; set; } = string.Empty;
    public string Jam { get; set; } = string.Empty;
    public string Kedalaman { get; set; } = string.Empty;
    public string Potensi { get; set; } = string.Empty;
    public string ShakemapUrl { get; set; } = string.Empty;
    public bool IsEarthquake { get; set; } = true;
    public BmkgAlertLevel Level { get; set; } = BmkgAlertLevel.Red;
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>Gempa M &lt; 3 kuning, M 3 sampai &lt; 5 oranye, M &gt;= 5 atau berpotensi tsunami merah.</summary>
    public static BmkgAlertLevel LevelForEarthquake(double magnitude, bool potentialTsunami)
        => potentialTsunami || magnitude >= 5.0 ? BmkgAlertLevel.Red
         : magnitude >= 3.0 ? BmkgAlertLevel.Orange
         : BmkgAlertLevel.Yellow;
}

/// <summary>Tingkat keparahan notifikasi BMKG; menentukan warna bingkai notch.</summary>
public enum BmkgAlertLevel
{
    Red,
    Orange,
    Yellow
}
