using Microsoft.AspNetCore.Components;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SenangMemberApp.Shared.Components
{
    public partial class PhoneNumpad
    {
        [Parameter] public bool IsOpen { get; set; }
        [Parameter] public EventCallback<bool> IsOpenChanged { get; set; }
        [Parameter] public string? PhoneNumber { get; set; }
        [Parameter] public string InitialValue { get; set; } = string.Empty;
        [Parameter] public EventCallback<string> PhoneNumberChanged { get; set; }
        [Parameter] public EventCallback<string> OnSave { get; set; }
        [Parameter] public EventCallback OnClose { get; set; }
        [Parameter] public int ZIndexBackdrop { get; set; } = 9999;

        private bool hasSelectedCountry = false;
        private string selectedPrefix = "60";
        private string selectedIso = "MYS";
        private string bodyDigits = string.Empty;
        private bool isOpenPrev;
        private bool showDropdown = false;
        private string countrySearch = string.Empty;

        // ==================== COUNTRY LIST ====================
        private static readonly List<CountryInfo> AllCountries = new()
        {
            new("ABW", "Aruba", "297", "🇦🇼"),
            new("AFG", "Afghanistan", "93", "🇦🇫"),
            new("AGO", "Angola", "244", "🇦🇴"),
            new("AIA", "Anguilla", "1", "🇦🇮"),
            new("ALA", "Aland Islands", "358", "🇦🇽"),
            new("ALB", "Albania", "355", "🇦🇱"),
            new("AND", "Andorra", "376", "🇦🇩"),
            new("ARE", "United Arab Emirates", "971", "🇦🇪"),
            new("ARG", "Argentina", "54", "🇦🇷"),
            new("ARM", "Armenia", "374", "🇦🇲"),
            new("ASM", "American Samoa", "1", "🇦🇸"),
            new("ATA", "Antarctica", "672", "🇦🇶"),
            new("ATF", "French Southern Territories", "262", "🇹🇫"),
            new("ATG", "Antigua And Barbuda", "1", "🇦🇬"),
            new("AUS", "Australia", "61", "🇦🇺"),
            new("AUT", "Austria", "43", "🇦🇹"),
            new("AZE", "Azerbaijan", "994", "🇦🇿"),
            new("BDI", "Burundi", "257", "🇧🇮"),
            new("BEL", "Belgium", "32", "🇧🇪"),
            new("BEN", "Benin", "229", "🇧🇯"),
            new("BES", "Bonaire, Sint Eustatius And Saba", "599", "🇧🇶"),
            new("BFA", "Burkina Faso", "226", "🇧🇫"),
            new("BGD", "Bangladesh", "880", "🇧🇩"),
            new("BGR", "Bulgaria", "359", "🇧🇬"),
            new("BHR", "Bahrain", "973", "🇧🇭"),
            new("BHS", "Bahamas", "1", "🇧🇸"),
            new("BIH", "Bosnia And Herzegovina", "387", "🇧🇦"),
            new("BLM", "Saint Barthelemy", "590", "🇧🇱"),
            new("BLR", "Belarus", "375", "🇧🇾"),
            new("BLZ", "Belize", "501", "🇧🇿"),
            new("BMU", "Bermuda", "1", "🇧🇲"),
            new("BOL", "Bolivia", "591", "🇧🇴"),
            new("BRA", "Brazil", "55", "🇧🇷"),
            new("BRB", "Barbados", "1", "🇧🇧"),
            new("BRN", "Brunei Darussalam", "673", "🇧🇳"),
            new("BTN", "Bhutan", "975", "🇧🇹"),
            new("BVT", "Bouvet Island", "47", "🇧🇻"),
            new("BWA", "Botswana", "267", "🇧🇼"),
            new("CAF", "Central African Republic", "236", "🇨🇫"),
            new("CAN", "Canada", "1", "🇨🇦"),
            new("CCK", "Cocos Island", "61", "🇨🇨"),
            new("CHE", "Switzerland", "41", "🇨🇭"),
            new("CHL", "Chile", "56", "🇨🇱"),
            new("CHN", "China", "86", "🇨🇳"),
            new("CIV", "Cote D'Ivoire", "225", "🇨🇮"),
            new("CMR", "Cameroon", "237", "🇨🇲"),
            new("COD", "Congo, The Democratic Republic", "243", "🇨🇩"),
            new("COG", "Congo", "242", "🇨🇬"),
            new("COK", "Cook Islands", "682", "🇨🇰"),
            new("COL", "Colombia", "57", "🇨🇴"),
            new("COM", "Comoros", "269", "🇰🇲"),
            new("CPV", "Cape Verde", "238", "🇨🇻"),
            new("CRI", "Costa Rica", "506", "🇨🇷"),
            new("CUB", "Cuba", "53", "🇨🇺"),
            new("CUW", "Curacao", "599", "🇨🇼"),
            new("CXR", "Christmas Islands", "61", "🇨🇽"),
            new("CYM", "Cayman Islands", "1", "🇰🇾"),
            new("CYP", "Cyprus", "357", "🇨🇾"),
            new("CZE", "Czech Republic", "420", "🇨🇿"),
            new("DEU", "Germany", "49", "🇩🇪"),
            new("DJI", "Djibouti", "253", "🇩🇯"),
            new("DMA", "Dominica", "1", "🇩🇲"),
            new("DNK", "Denmark", "45", "🇩🇰"),
            new("DOM", "Dominican Republic", "1", "🇩🇴"),
            new("DZA", "Algeria", "213", "🇩🇿"),
            new("ECU", "Ecuador", "593", "🇪🇨"),
            new("EGY", "Egypt", "20", "🇪🇬"),
            new("ERI", "Eritrea", "291", "🇪🇷"),
            new("ESH", "Western Sahara", "212", "🇪🇭"),
            new("ESP", "Spain", "34", "🇪🇸"),
            new("EST", "Estonia", "372", "🇪🇪"),
            new("ETH", "Ethiopia", "251", "🇪🇹"),
            new("FIN", "Finland", "358", "🇫🇮"),
            new("FJI", "Fiji", "679", "🇫🇯"),
            new("FLK", "Falkland Islands (Malvinas)", "500", "🇫🇰"),
            new("FRA", "France", "33", "🇫🇷"),
            new("FRO", "Faeroe Islands", "298", "🇫🇴"),
            new("FSM", "Micronesia Federated States Of", "691", "🇫🇲"),
            new("GAB", "Gabon", "241", "🇬🇦"),
            new("GBR", "United Kingdom", "44", "🇬🇧"),
            new("GEO", "Georgia", "995", "🇬🇪"),
            new("GGY", "Guernsey", "44", "🇬🇬"),
            new("GHA", "Ghana", "233", "🇬🇭"),
            new("GIB", "Gibraltar", "350", "🇬🇮"),
            new("GIN", "Guinea", "224", "🇬🇳"),
            new("GLP", "Guadeloupe", "590", "🇬🇵"),
            new("GMB", "Gambia", "220", "🇬🇲"),
            new("GNB", "Guinea-Bissau", "245", "🇬🇼"),
            new("GNQ", "Equatorial Guinea", "240", "🇬🇶"),
            new("GRC", "Greece", "30", "🇬🇷"),
            new("GRD", "Grenada", "1", "🇬🇩"),
            new("GRL", "Greenland", "299", "🇬🇱"),
            new("GTM", "Guatemala", "502", "🇬🇹"),
            new("GUF", "French Guiana", "594", "🇬🇫"),
            new("GUM", "Guam", "1", "🇬🇺"),
            new("GUY", "Guyana", "592", "🇬🇾"),
            new("HKG", "Hong Kong", "852", "🇭🇰"),
            new("HMD", "Heard And Mcdonald Islands", "672", "🇭🇲"),
            new("HND", "Honduras", "504", "🇭🇳"),
            new("HRV", "Croatia", "385", "🇭🇷"),
            new("HTI", "Haiti", "509", "🇭🇹"),
            new("HUN", "Hungary", "36", "🇭🇺"),
            new("IDN", "Indonesia", "62", "🇮🇩"),
            new("IMN", "Isle Of Man", "44", "🇮🇲"),
            new("IND", "India", "91", "🇮🇳"),
            new("IOT", "British Indian Ocean Territory", "246", "🇮🇴"),
            new("IRL", "Ireland", "353", "🇮🇪"),
            new("IRN", "Iran", "98", "🇮🇷"),
            new("IRQ", "Iraq", "964", "🇮🇶"),
            new("ISL", "Iceland", "354", "🇮🇸"),
            new("ISR", "Israel", "972", "🇮🇱"),
            new("ITA", "Italy", "39", "🇮🇹"),
            new("JAM", "Jamaica", "1", "🇯🇲"),
            new("JEY", "Jersey (Channel Islands)", "44", "🇯🇪"),
            new("JOR", "Jordan", "962", "🇯🇴"),
            new("JPN", "Japan", "81", "🇯🇵"),
            new("KAZ", "Kazakhstan", "7", "🇰🇿"),
            new("KEN", "Kenya", "254", "🇰🇪"),
            new("KGZ", "Kyrgyzstan", "996", "🇰🇬"),
            new("KHM", "Cambodia", "855", "🇰🇭"),
            new("KIR", "Kiribati", "686", "🇰🇮"),
            new("KNA", "ST.Kitts And Nevis", "1", "🇰🇳"),
            new("KOR", "The Republic of Korea", "82", "🇰🇷"),
            new("KWT", "Kuwait", "965", "🇰🇼"),
            new("LAO", "Laos", "856", "🇱🇦"),
            new("LBN", "Lebanon", "961", "🇱🇧"),
            new("LBR", "Liberia", "231", "🇱🇷"),
            new("LBY", "Libya", "218", "🇱🇾"),
            new("LCA", "Saint Lucia", "1", "🇱🇨"),
            new("LIE", "Liechtenstein", "423", "🇱🇮"),
            new("LKA", "Sri Lanka", "94", "🇱🇰"),
            new("LSO", "Lesotho", "266", "🇱🇸"),
            new("LTU", "Lithuania", "370", "🇱🇹"),
            new("LUX", "Luxembourg", "352", "🇱🇺"),
            new("LVA", "Latvia", "371", "🇱🇻"),
            new("MAC", "Macao", "853", "🇲🇴"),
            new("MAF", "Saint Martin (French Part)", "590", "🇲🇫"),
            new("MAR", "Morocco", "212", "🇲🇦"),
            new("MCO", "Monaco", "377", "🇲🇨"),
            new("MDA", "Moldova", "373", "🇲🇩"),
            new("MDG", "Madagascar", "261", "🇲🇬"),
            new("MDV", "Maldives", "960", "🇲🇻"),
            new("MEX", "Mexico", "52", "🇲🇽"),
            new("MHL", "Marshall Islands", "692", "🇲🇭"),
            new("MKD", "North Macedonia", "389", "🇲🇰"),
            new("MLI", "Mali", "223", "🇲🇱"),
            new("MLT", "Malta", "356", "🇲🇹"),
            new("MMR", "Myanmar", "95", "🇲🇲"),
            new("MNE", "Montenegro", "382", "🇲🇪"),
            new("MNG", "Mongolia", "976", "🇲🇳"),
            new("MNP", "Northern Mariana Islands", "1", "🇲🇵"),
            new("MOZ", "Mozambique", "258", "🇲🇿"),
            new("MRT", "Mauritania", "222", "🇲🇷"),
            new("MSR", "Montserrat", "1", "🇲🇸"),
            new("MTQ", "Martinique", "596", "🇲🇶"),
            new("MUS", "Mauritius", "230", "🇲🇺"),
            new("MWI", "Malawi", "265", "🇲🇼"),
            new("MYS", "Malaysia", "60", "🇲🇾"),
            new("MYT", "Mayotte", "262", "🇾🇹"),
            new("NAM", "Namibia", "264", "🇳🇦"),
            new("NCL", "New Caledonia", "687", "🇳🇨"),
            new("NER", "Niger", "227", "🇳🇪"),
            new("NFK", "Norfolk Island", "672", "🇳🇫"),
            new("NGA", "Nigeria", "234", "🇳🇬"),
            new("NIC", "Nicaragua", "505", "🇳🇮"),
            new("NIU", "Niue", "683", "🇳🇺"),
            new("NLD", "Netherlands", "31", "🇳🇱"),
            new("NOR", "Norway", "47", "🇳🇴"),
            new("NPL", "Nepal", "977", "🇳🇵"),
            new("NRU", "Nauru", "674", "🇳🇷"),
            new("NZL", "New Zealand", "64", "🇳🇿"),
            new("OMN", "Oman", "968", "🇴🇲"),
            new("PAK", "Pakistan", "92", "🇵🇰"),
            new("PAN", "Panama", "507", "🇵🇦"),
            new("PCN", "Pitcairn", "64", "🇵🇳"),
            new("PER", "Peru", "51", "🇵🇪"),
            new("PHL", "Philippines", "63", "🇵🇭"),
            new("PLW", "Palau", "680", "🇵🇼"),
            new("PNG", "Papua New Guinea", "675", "🇵🇬"),
            new("POL", "Poland", "48", "🇵🇱"),
            new("PRI", "Puerto Rico", "1", "🇵🇷"),
            new("PRK", "North Korea", "850", "🇰🇵"),
            new("PRT", "Portugal", "351", "🇵🇹"),
            new("PRY", "Paraguay", "595", "🇵🇾"),
            new("PSE", "Palestinian Territory", "970", "🇵🇸"),
            new("PYF", "French Polynesia", "689", "🇵🇫"),
            new("QAT", "Qatar", "974", "🇶🇦"),
            new("REU", "Reunion", "262", "🇷🇪"),
            new("ROU", "Romania", "40", "🇷🇴"),
            new("RUS", "Russia", "7", "🇷🇺"),
            new("RWA", "Rwanda", "250", "🇷🇼"),
            new("SAU", "Saudi Arabia", "966", "🇸🇦"),
            new("SDN", "Sudan", "249", "🇸🇩"),
            new("SEN", "Senegal", "221", "🇸🇳"),
            new("SGP", "Singapore", "65", "🇸🇬"),
            new("SGS", "South Georgia", "500", "🇬🇸"),
            new("SHN", "St Helena", "290", "🇸🇭"),
            new("SJM", "Svalbard", "47", "🇸🇯"),
            new("SLB", "Solomon Islands", "677", "🇸🇧"),
            new("SLE", "Sierra Leone", "232", "🇸🇱"),
            new("SLV", "El Salvador", "503", "🇸🇻"),
            new("SMR", "San Marino", "378", "🇸🇲"),
            new("SOM", "Somalia", "252", "🇸🇴"),
            new("SPM", "St Pierre and Miquelon", "508", "🇵🇲"),
            new("SRB", "Serbia", "381", "🇷🇸"),
            new("SSD", "South Sudan", "211", "🇸🇸"),
            new("STP", "Sao Tome And Principe", "239", "🇸🇹"),
            new("SUR", "Suriname", "597", "🇸🇷"),
            new("SVK", "Slovakia", "421", "🇸🇰"),
            new("SVN", "Slovenia", "386", "🇸🇮"),
            new("SWE", "Sweden", "46", "🇸🇪"),
            new("SWZ", "Eswatini", "268", "🇸🇿"),
            new("SXM", "Sint Maarten", "1", "🇸🇽"),
            new("SYC", "Seychelles", "248", "🇸🇨"),
            new("SYR", "Syria", "963", "🇸🇾"),
            new("TCA", "Turks And Caicos Islands", "1", "🇹🇨"),
            new("TCD", "Chad", "235", "🇹🇩"),
            new("TGO", "Togo", "228", "🇹🇬"),
            new("THA", "Thailand", "66", "🇹🇭"),
            new("TJK", "Tajikistan", "992", "🇹🇯"),
            new("TKL", "Tokelau", "690", "🇹🇰"),
            new("TKM", "Turkmenistan", "993", "🇹🇲"),
            new("TLS", "Timor-Leste", "670", "🇹🇱"),
            new("TON", "Tonga", "676", "🇹🇴"),
            new("TTO", "Trinidad And Tobago", "1", "🇹🇹"),
            new("TUN", "Tunisia", "216", "🇹🇳"),
            new("TUR", "Türkiye", "90", "🇹🇷"),
            new("TUV", "Tuvalu", "688", "🇹🇻"),
            new("TWN", "Taiwan", "886", "🇹🇼"),
            new("TZA", "Tanzania", "255", "🇹🇿"),
            new("UGA", "Uganda", "256", "🇺🇬"),
            new("UKR", "Ukraine", "380", "🇺🇦"),
            new("UMI", "US Minor Outlying Islands", "1", "🇺🇲"),
            new("URY", "Uruguay", "598", "🇺🇾"),
            new("USA", "United States", "1", "🇺🇸"),
            new("UZB", "Uzbekistan", "998", "🇺🇿"),
            new("VAT", "Vatican City", "379", "🇻🇦"),
            new("VCT", "Saint Vincent", "1", "🇻🇨"),
            new("VEN", "Venezuela", "58", "🇻🇪"),
            new("VGB", "Virgin Islands (British)", "1", "🇻🇬"),
            new("VIR", "Virgin Islands (US)", "1", "🇻🇮"),
            new("VNM", "Vietnam", "84", "🇻🇳"),
            new("VUT", "Vanuatu", "678", "🇻🇺"),
            new("WLF", "Wallis And Futuna Islands", "681", "🇼🇫"),
            new("WSM", "Samoa", "685", "🇼🇸"),
            new("YEM", "Yemen", "967", "🇾🇪"),
            new("ZAF", "South Africa", "27", "🇿🇦"),
            new("ZMB", "Zambia", "260", "🇿🇲"),
            new("ZWE", "Zimbabwe", "263", "🇿🇼"),
        };

        private IEnumerable<CountryInfo> FilteredCountries
        {
            get
            {
                var list = AllCountries.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(countrySearch))
                {
                    list = list.Where(c =>
                        c.Name.Contains(countrySearch, StringComparison.OrdinalIgnoreCase) ||
                        c.Iso3.Contains(countrySearch, StringComparison.OrdinalIgnoreCase) ||
                        c.DialCode.Contains(countrySearch));
                }

                return list
                    .OrderBy(c => c.Iso3 switch
                    {
                        "MYS" => 0,
                        "SGP" => 1,
                        "THA" => 2,
                        "IDN" => 3,
                        "PHL" => 4,
                        _ => 5
                    })
                    .ThenBy(c => c.Name);
            }
        }

        protected override void OnParametersSet()
        {
            if (IsOpen && !isOpenPrev)
            {
                showDropdown = false;
                countrySearch = string.Empty;

                var incoming = !string.IsNullOrWhiteSpace(PhoneNumber) ? PhoneNumber : InitialValue;

                if (!string.IsNullOrWhiteSpace(incoming))
                {
                    // Try to detect the country from the incoming value
                    ParseInitialValue(incoming);
                    hasSelectedCountry = true;
                }
                else
                {
                    // Fresh entry: user must pick a country first
                    selectedPrefix = "60";
                    selectedIso = "MYS";
                    bodyDigits = string.Empty;
                    hasSelectedCountry = false;
                }
            }
            isOpenPrev = IsOpen;
        }

        private void ParseInitialValue(string raw)
        {
            // Strip everything except digits
            var digits = new string(raw.Where(char.IsDigit).ToArray());

            if (string.IsNullOrEmpty(digits))
            {
                selectedPrefix = "60";
                selectedIso = "MYS";
                bodyDigits = string.Empty;
                return;
            }

            // Longest matching dial code wins
            var candidates = AllCountries
                .Where(c => digits.StartsWith(c.DialCode))
                .OrderByDescending(c => c.DialCode.Length)
                .ToList();

            CountryInfo? match = null;

            if (candidates.Count > 0)
            {
                var longest = candidates[0].DialCode.Length;
                var tied = candidates.Where(c => c.DialCode.Length == longest).ToList();

                if (tied.Count == 1)
                {
                    match = tied[0];
                }
                else
                {
                    // Prefer well-known "primary" countries for shared dial codes
                    match = tied.FirstOrDefault(c => IsPrimaryForDialCode(c.Iso3))
                         ?? tied[0];
                }
            }

            if (match != null)
            {
                selectedPrefix = match.DialCode;
                selectedIso = match.Iso3;
                bodyDigits = digits.Substring(match.DialCode.Length);
            }
            else if (digits.StartsWith("0"))
            {
                // Local Malaysian number format (e.g. 0123456789)
                selectedPrefix = "60";
                selectedIso = "MYS";
                bodyDigits = digits.Substring(1);
            }
            else
            {
                // Unknown dial code — default to Malaysia and use raw digits
                selectedPrefix = "60";
                selectedIso = "MYS";
                bodyDigits = digits;
            }

            // Cap to the country's max
            var (_, max) = GetBodyLengthRange();
            if (bodyDigits.Length > max)
                bodyDigits = bodyDigits.Substring(0, max);
        }

        private static bool IsPrimaryForDialCode(string iso) => iso switch
        {
            // +1 — the "canonical" NANP country
            "USA" => true,

            // +7
            "RUS" => true,

            // +44
            "GBR" => true,

            // +47
            "NOR" => true,

            // +61
            "AUS" => true,

            // +212
            "MAR" => true,

            // +262
            "REU" => true,

            // +358
            "FIN" => true,

            // +500
            "FLK" => true,

            // +590
            "GLP" => true,

            // +599
            "CUW" => true,

            // +672
            "ATA" => true,

            // +262 (Réunion/Mayotte/ATF) also shares with the above
            _ => false
        };

        private (int Min, int Max) GetBodyLengthRange()
        {
            return selectedIso switch
            {
                // ── Southeast Asia ────────────────────────────────────────────────
                "MYS" => (8, 10),   // Malaysia
                "SGP" => (8, 8),    // Singapore
                "THA" => (8, 9),    // Thailand
                "IDN" => (8, 12),   // Indonesia
                "PHL" => (10, 10),  // Philippines
                "VNM" => (9, 10),   // Vietnam
                "KHM" => (8, 9),    // Cambodia
                "LAO" => (8, 10),   // Laos
                "MMR" => (7, 10),   // Myanmar
                "BRN" => (7, 7),    // Brunei

                // ── East Asia ─────────────────────────────────────────────────────
                "CHN" => (11, 11),  // China
                "HKG" => (8, 8),    // Hong Kong
                "MAC" => (8, 8),    // Macao
                "TWN" => (9, 9),    // Taiwan
                "JPN" => (10, 10),  // Japan
                "KOR" => (9, 10),   // South Korea
                "PRK" => (9, 10),   // North Korea
                "MNG" => (8, 8),    // Mongolia

                // ── South Asia ────────────────────────────────────────────────────
                "IND" => (10, 10),  // India
                "PAK" => (10, 10),  // Pakistan
                "BGD" => (10, 10),  // Bangladesh
                "LKA" => (9, 9),    // Sri Lanka
                "NPL" => (10, 10),  // Nepal
                "BTN" => (7, 8),    // Bhutan
                "MDV" => (7, 7),    // Maldives
                "AFG" => (9, 9),    // Afghanistan

                // ── Middle East ───────────────────────────────────────────────────
                "ARE" => (9, 9),    // UAE
                "SAU" => (9, 9),    // Saudi Arabia
                "QAT" => (8, 8),    // Qatar
                "KWT" => (8, 8),    // Kuwait
                "BHR" => (8, 8),    // Bahrain
                "OMN" => (8, 8),    // Oman
                "YEM" => (9, 9),    // Yemen
                "JOR" => (9, 9),    // Jordan
                "LBN" => (7, 8),    // Lebanon
                "SYR" => (9, 9),    // Syria
                "IRQ" => (10, 10),  // Iraq
                "IRN" => (10, 10),  // Iran
                "ISR" => (9, 9),    // Israel
                "PSE" => (9, 9),    // Palestine
                "TUR" => (10, 10),  // Türkiye

                // ── NANP (+1) — all fixed 10 digits ──────────────────────────────
                "USA" or "CAN" or "AIA" or "ASM" or "ATG" or "BHS" or "BMU"
                    or "BRB" or "CYM" or "DMA" or "DOM" or "GRD" or "GUM"
                    or "JAM" or "KNA" or "LCA" or "MNP" or "MSR" or "PRI"
                    or "SXM" or "TCA" or "TTO" or "UMI" or "VCT" or "VGB"
                    or "VIR" => (10, 10),

                // ── Europe ────────────────────────────────────────────────────────
                "GBR" or "GGY" or "IMN" or "JEY" => (10, 10),
                "IRL" => (7, 9),
                "FRA" => (9, 9),
                "DEU" => (5, 11),
                "ITA" => (6, 11),
                "ESP" => (9, 9),
                "PRT" => (9, 9),
                "NLD" => (9, 9),
                "BEL" => (8, 9),
                "LUX" => (8, 9),
                "CHE" => (9, 9),
                "AUT" => (4, 11),
                "DNK" => (8, 8),
                "SWE" => (7, 9),
                "NOR" or "SJM" or "BVT" => (8, 8),
                "FIN" or "ALA" => (5, 10),
                "ISL" => (7, 7),
                "POL" => (9, 9),
                "CZE" => (9, 9),
                "SVK" => (9, 9),
                "HUN" => (8, 9),
                "ROU" => (9, 9),
                "BGR" => (8, 9),
                "GRC" => (10, 10),
                "HRV" => (8, 9),
                "SVN" => (8, 8),
                "SRB" => (8, 9),
                "BIH" => (8, 8),
                "MKD" => (8, 8),
                "MNE" => (8, 8),
                "ALB" => (8, 9),
                "MDA" => (8, 8),
                "UKR" => (9, 9),
                "BLR" => (9, 9),
                "RUS" or "KAZ" => (10, 10),
                "EST" => (7, 8),
                "LVA" => (8, 8),
                "LTU" => (8, 8),
                "CYP" => (8, 8),
                "MLT" => (8, 8),
                "AND" => (6, 6),
                "MCO" => (8, 8),
                "SMR" => (6, 10),
                "VAT" => (6, 10),
                "LIE" => (7, 7),
                "GIB" => (8, 8),

                // ── Oceania ───────────────────────────────────────────────────────
                "AUS" or "CCK" or "CXR" => (9, 9),
                "NZL" => (8, 9),
                "FJI" => (7, 7),
                "PNG" => (7, 8),
                "SLB" => (5, 5),
                "VUT" => (5, 7),
                "WSM" => (5, 7),
                "TON" => (5, 5),
                "KIR" => (5, 5),
                "NRU" => (7, 7),
                "TUV" => (5, 5),
                "PLW" => (7, 7),
                "FSM" => (7, 7),
                "MHL" => (7, 7),
                "COK" => (5, 5),
                "NIU" => (4, 4),
                "TKL" => (4, 4),
                "PCN" => (4, 9),
                "NFK" => (6, 6),
                "NCL" => (6, 6),
                "PYF" => (6, 6),
                "WLF" => (6, 6),

                // ── Latin America & Caribbean ────────────────────────────────────
                "MEX" => (10, 10),
                "BRA" => (10, 11),
                "ARG" => (10, 10),
                "CHL" => (9, 9),
                "COL" => (10, 10),
                "PER" => (9, 9),
                "VEN" => (10, 10),
                "ECU" => (8, 9),
                "BOL" => (8, 8),
                "PRY" => (9, 9),
                "URY" => (8, 8),
                "GUY" => (7, 7),
                "SUR" => (6, 7),
                "GUF" => (9, 9),
                "CRI" => (8, 8),
                "PAN" => (7, 8),
                "NIC" => (8, 8),
                "HND" => (8, 8),
                "SLV" => (8, 8),
                "GTM" => (8, 8),
                "BLZ" => (7, 7),
                "CUB" => (8, 8),
                "HTI" => (8, 8),

                // ── Africa ────────────────────────────────────────────────────────
                "ZAF" => (9, 9),
                "EGY" => (10, 10),
                "MAR" or "ESH" => (9, 9),
                "DZA" => (9, 9),
                "TUN" => (8, 8),
                "LBY" => (9, 9),
                "SDN" or "SSD" => (9, 9),
                "ETH" => (9, 9),
                "KEN" => (9, 9),
                "TZA" => (9, 9),
                "UGA" => (9, 9),
                "RWA" => (9, 9),
                "BDI" => (8, 8),
                "NGA" => (10, 10),
                "GHA" => (9, 9),
                "CIV" => (10, 10),
                "SEN" => (9, 9),
                "CMR" => (9, 9),
                "COD" or "COG" => (9, 9),
                "AGO" => (9, 9),
                "MOZ" => (9, 9),
                "ZMB" => (9, 9),
                "ZWE" => (9, 9),
                "BWA" => (8, 8),
                "NAM" => (9, 9),
                "MWI" => (9, 9),
                "MDG" => (9, 9),
                "MUS" => (8, 8),
                "REU" or "MYT" => (9, 9),
                "SYC" => (7, 7),
                "COM" => (7, 7),
                "DJI" => (8, 8),
                "SOM" => (8, 8),
                "ERI" => (7, 7),
                "GAB" => (8, 8),
                "GNQ" => (9, 9),
                "CAF" => (8, 8),
                "TCD" => (8, 8),
                "NER" => (8, 8),
                "MLI" => (8, 8),
                "BFA" => (8, 8),
                "BEN" => (8, 8),
                "TGO" => (8, 8),
                "GIN" => (9, 9),
                "GNB" => (9, 9),
                "SLE" => (8, 8),
                "LBR" => (8, 8),
                "GMB" => (7, 7),
                "CPV" => (7, 7),
                "STP" => (7, 7),
                "MRT" => (8, 8),
                "LSO" => (8, 8),
                "SWZ" => (8, 8),
                "SHN" => (5, 5),
                "IOT" => (7, 7),

                // ── Special / remote territories ─────────────────────────────────
                "ATA" => (4, 15),
                "ATF" => (9, 9),
                "SGS" => (5, 5),
                "FLK" => (5, 5),
                "SPM" => (6, 6),
                "BLM" or "MAF" or "GLP" or "MTQ" => (9, 9),
                "CUW" or "BES" => (7, 7),
                "ABW" => (7, 7),

                // ── Fallback: prefix-based, then safe default ────────────────────
                _ => selectedPrefix switch
                {
                    "1" => (10, 10),
                    "7" => (10, 10),
                    "20" => (10, 10),
                    "27" => (9, 9),
                    "30" => (10, 10),
                    "31" => (9, 9),
                    "32" => (8, 9),
                    "33" => (9, 9),
                    "34" => (9, 9),
                    "36" => (8, 9),
                    "39" => (6, 11),
                    "40" => (9, 9),
                    "41" => (9, 9),
                    "43" => (4, 11),
                    "44" => (10, 10),
                    "45" => (8, 8),
                    "46" => (7, 9),
                    "47" => (8, 8),
                    "48" => (9, 9),
                    "49" => (5, 11),
                    "51" => (9, 9),
                    "52" => (10, 10),
                    "54" => (10, 10),
                    "55" => (10, 11),
                    "56" => (9, 9),
                    "57" => (10, 10),
                    "58" => (10, 10),
                    "60" => (8, 10),
                    "61" => (9, 9),
                    "62" => (8, 12),
                    "63" => (10, 10),
                    "64" => (8, 9),
                    "65" => (8, 8),
                    "66" => (8, 9),
                    "81" => (10, 10),
                    "82" => (9, 10),
                    "84" => (9, 10),
                    "86" => (11, 11),
                    "90" => (10, 10),
                    "91" => (10, 10),
                    "92" => (10, 10),
                    "93" => (9, 9),
                    "94" => (9, 9),
                    "95" => (7, 10),
                    "98" => (10, 10),
                    "212" => (9, 9),
                    "213" => (9, 9),
                    "216" => (8, 8),
                    "218" => (9, 9),
                    "220" => (7, 7),
                    "221" => (9, 9),
                    "222" => (8, 8),
                    "223" => (8, 8),
                    "224" => (9, 9),
                    "225" => (10, 10),
                    "226" => (8, 8),
                    "227" => (8, 8),
                    "228" => (8, 8),
                    "229" => (8, 8),
                    "230" => (8, 8),
                    "231" => (8, 8),
                    "232" => (8, 8),
                    "233" => (9, 9),
                    "234" => (10, 10),
                    "235" => (8, 8),
                    "236" => (8, 8),
                    "237" => (9, 9),
                    "238" => (7, 7),
                    "239" => (7, 7),
                    "240" => (9, 9),
                    "241" => (8, 8),
                    "242" => (9, 9),
                    "243" => (9, 9),
                    "244" => (9, 9),
                    "245" => (9, 9),
                    "246" => (7, 7),
                    "248" => (7, 7),
                    "249" => (9, 9),
                    "250" => (9, 9),
                    "251" => (9, 9),
                    "252" => (8, 8),
                    "253" => (8, 8),
                    "254" => (9, 9),
                    "255" => (9, 9),
                    "256" => (9, 9),
                    "257" => (8, 8),
                    "258" => (9, 9),
                    "260" => (9, 9),
                    "261" => (9, 9),
                    "262" => (9, 9),
                    "263" => (9, 9),
                    "264" => (9, 9),
                    "265" => (9, 9),
                    "266" => (8, 8),
                    "267" => (8, 8),
                    "268" => (8, 8),
                    "269" => (7, 7),
                    "290" => (5, 5),
                    "291" => (7, 7),
                    "297" => (7, 7),
                    "298" => (6, 6),
                    "299" => (6, 6),
                    "350" => (8, 8),
                    "351" => (9, 9),
                    "352" => (8, 9),
                    "353" => (7, 9),
                    "354" => (7, 7),
                    "355" => (8, 9),
                    "356" => (8, 8),
                    "357" => (8, 8),
                    "358" => (5, 10),
                    "359" => (8, 9),
                    "370" => (8, 8),
                    "371" => (8, 8),
                    "372" => (7, 8),
                    "373" => (8, 8),
                    "374" => (8, 8),
                    "375" => (9, 9),
                    "376" => (6, 6),
                    "377" => (8, 8),
                    "378" => (6, 10),
                    "379" => (6, 10),
                    "380" => (9, 9),
                    "381" => (8, 9),
                    "382" => (8, 8),
                    "385" => (8, 9),
                    "386" => (8, 8),
                    "387" => (8, 8),
                    "389" => (8, 8),
                    "420" => (9, 9),
                    "421" => (9, 9),
                    "423" => (7, 7),
                    "500" => (5, 5),
                    "501" => (7, 7),
                    "502" => (8, 8),
                    "503" => (8, 8),
                    "504" => (8, 8),
                    "505" => (8, 8),
                    "506" => (8, 8),
                    "507" => (7, 8),
                    "508" => (6, 6),
                    "509" => (8, 8),
                    "590" => (9, 9),
                    "591" => (8, 8),
                    "592" => (7, 7),
                    "593" => (8, 9),
                    "594" => (9, 9),
                    "595" => (9, 9),
                    "596" => (9, 9),
                    "597" => (6, 7),
                    "598" => (8, 8),
                    "599" => (7, 7),
                    "670" => (8, 8),
                    "672" => (6, 6),
                    "673" => (7, 7),
                    "674" => (7, 7),
                    "675" => (7, 8),
                    "676" => (5, 5),
                    "677" => (5, 5),
                    "678" => (5, 7),
                    "679" => (7, 7),
                    "680" => (7, 7),
                    "681" => (6, 6),
                    "682" => (5, 5),
                    "683" => (4, 4),
                    "685" => (5, 7),
                    "686" => (5, 5),
                    "687" => (6, 6),
                    "688" => (5, 5),
                    "689" => (6, 6),
                    "690" => (4, 4),
                    "691" => (7, 7),
                    "692" => (7, 7),
                    "850" => (9, 10),
                    "852" => (8, 8),
                    "853" => (8, 8),
                    "855" => (8, 9),
                    "856" => (8, 10),
                    "880" => (10, 10),
                    "886" => (9, 9),
                    "960" => (7, 7),
                    "961" => (7, 8),
                    "962" => (9, 9),
                    "963" => (9, 9),
                    "964" => (10, 10),
                    "965" => (8, 8),
                    "966" => (9, 9),
                    "967" => (9, 9),
                    "968" => (8, 8),
                    "970" => (9, 9),
                    "971" => (9, 9),
                    "972" => (9, 9),
                    "973" => (8, 8),
                    "974" => (8, 8),
                    "975" => (7, 8),
                    "976" => (8, 8),
                    "977" => (10, 10),
                    "992" => (9, 9),
                    "993" => (8, 8),
                    "994" => (9, 9),
                    "995" => (9, 9),
                    "996" => (9, 9),
                    "998" => (9, 9),
                    _ => (4, 15),
                }
            };
        }

        private bool IsValidLeadingDigit()
        {
            if (string.IsNullOrEmpty(bodyDigits)) return false;
            var first = bodyDigits[0];

            return selectedIso switch
            {
                // ── Southeast Asia ────────────────────────────────────────────────
                // MY mobile: 1; landline: 3–9
                "MYS" => first is '1' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // SG: mobile 8/9, landline 6, IP Telephony 3
                "SGP" => first is '3' or '6' or '8' or '9',

                // TH: mobile 6/8/9, landline 2
                "THA" => first is '2' or '6' or '8' or '9',

                // ID: mobile 8, landline 2/3/4/5/6/7
                "IDN" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // PH: mobile 9, landline 2/3/4/5/6/7/8
                "PHL" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // VN: mobile 3/5/7/8/9, landline 2/4/6
                "VNM" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // KH: mobile 1/6/7/8/9, landline 2/3/4/5
                "KHM" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // LA: mobile 2, landline 2
                "LAO" => first is '2',

                // MM: mobile 9, landline 1
                "MMR" => first is '1' or '9',

                // BN: mobile 7/8, landline 2/3
                "BRN" => first is '2' or '3' or '7' or '8',

                // ── East Asia ─────────────────────────────────────────────────────
                // CN: mobile 1, landline 2–9
                "CHN" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // HK: mobile 5/6/9, landline 2/3
                "HKG" => first is '2' or '3' or '5' or '6' or '9',

                // MO: mobile 6, landline 2/3/8
                "MAC" => first is '2' or '3' or '6' or '8',

                // TW: mobile 9, landline 2–8
                "TWN" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // JP: mobile 7/8/9, landline 2–6
                "JPN" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // KR: mobile 1, landline 2–6
                "KOR" => first is '1' or '2' or '3' or '4' or '5' or '6',

                // KP: mobile 1, landline 2–9
                "PRK" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // MN: mobile 8/9, landline 1/7
                "MNG" => first is '1' or '7' or '8' or '9',

                // ── South Asia ────────────────────────────────────────────────────
                // IN: mobile 6/7/8/9, landline 1–5
                "IND" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // PK: mobile 3, landline 2/4/5/6/7/8/9
                "PAK" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // BD: mobile 1, landline 2–9
                "BGD" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // LK: mobile 7, landline 1–6/8/9
                "LKA" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // NP: mobile 9, landline 1
                "NPL" => first is '1' or '9',

                // BT: mobile 1/7, landline 2–6
                "BTN" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7',

                // MV: mobile 7/9, landline 3–6
                "MDV" => first is '3' or '4' or '5' or '6' or '7' or '9',

                // AF: mobile 7, landline 2–6/8
                "AFG" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // ── Middle East ───────────────────────────────────────────────────
                // AE: mobile 5, landline 2–4/6/7/9
                "ARE" => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // SA: mobile 5, landline 1
                "SAU" => first is '1' or '5',

                // QA: mobile 3/5/6/7, landline 4
                "QAT" => first is '3' or '4' or '5' or '6' or '7',

                // KW: mobile 5/6/9, landline 2
                "KWT" => first is '2' or '5' or '6' or '9',

                // BH: mobile 3, landline 1/7
                "BHR" => first is '1' or '3' or '7',

                // OM: mobile 7/9, landline 2
                "OMN" => first is '2' or '7' or '9',

                // YE: mobile 7, landline 1–6
                "YEM" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7',

                // JO: mobile 7, landline 2–6/9
                "JOR" => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // LB: mobile 3/7/8, landline 1/4/5/6/9
                "LBN" => first is '1' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // SY: mobile 9, landline 1–7
                "SYR" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // IQ: mobile 7, landline 1–6
                "IRQ" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7',

                // IR: mobile 9, landline 1–8
                "IRN" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // IL: mobile 5, landline 2/3/4/8/9
                "ISR" => first is '2' or '3' or '4' or '5' or '8' or '9',

                // PS: mobile 5, landline 2/4/8/9
                "PSE" => first is '2' or '4' or '5' or '8' or '9',

                // TR: mobile 5, landline 2–4
                "TUR" => first is '2' or '3' or '4' or '5',

                // ── NANP (+1): first digit (area code) cannot be 0 or 1 ─────────
                "USA" or "CAN" or "AIA" or "ASM" or "ATG" or "BHS" or "BMU"
                    or "BRB" or "CYM" or "DMA" or "DOM" or "GRD" or "GUM"
                    or "JAM" or "KNA" or "LCA" or "MNP" or "MSR" or "PRI"
                    or "SXM" or "TCA" or "TTO" or "UMI" or "VCT" or "VGB"
                    or "VIR" => first is not '0' and not '1',

                // ── Europe ────────────────────────────────────────────────────────
                // UK: mobile 7, landline 1/2/3/8/9 (geographic starts 01/02)
                "GBR" or "GGY" or "IMN" or "JEY"
                    => first is '1' or '2' or '3' or '7' or '8' or '9',

                // IE: mobile 8, landline 1–7/9
                "IRL" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // FR: mobile 6/7, landline 1–5/8/9
                "FRA" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // DE: mobile 1, landline 2–9
                "DEU" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // IT: mobile 3, landline 0 (leading 0 is kept)
                "ITA" => first is '0' or '3',

                // ES: mobile 6/7, landline 8/9
                "ESP" => first is '6' or '7' or '8' or '9',

                // PT: mobile 9, landline 2
                "PRT" => first is '2' or '9',

                // NL: mobile 6, landline 1–5/7
                "NLD" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7',

                // BE: mobile 4, landline 1–3/5/8/9
                "BEL" => first is '1' or '2' or '3' or '4' or '5' or '8' or '9',

                // LU: mobile 6, landline 2/3/4/5/7/8/9
                "LUX" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // CH: mobile 7, landline 2–6/8/9
                "CHE" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // AT: mobile 6, landline 1–5/7
                "AUT" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7',

                // DK: mobile 2/3/4/5/6/7/8/9, landline same
                "DNK" => first is not '0' and not '1',

                // SE: mobile 7, landline 1–6/8/9
                "SWE" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // NO: mobile 4/9, landline 2/3/5/6/7
                "NOR" or "SJM" or "BVT"
                    => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // FI: mobile 4/5, landline 1–3/6–9
                "FIN" or "ALA"
                    => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // IS: mobile 6/7/8, landline 4/5
                "ISL" => first is '4' or '5' or '6' or '7' or '8',

                // PL: mobile 5/6/7/8, landline 1–4/9
                "POL" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // CZ: mobile 6/7, landline 2–5/9
                "CZE" => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // SK: mobile 9, landline 2–5
                "SVK" => first is '2' or '3' or '4' or '5' or '9',

                // HU: mobile 2/3/7, landline 1/5/6
                "HUN" => first is '1' or '2' or '3' or '5' or '6' or '7',

                // RO: mobile 7, landline 2/3
                "ROU" => first is '2' or '3' or '7',

                // BG: mobile 8/9, landline 2–7
                "BGR" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // GR: mobile 6/9, landline 2–5/7/8
                "GRC" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // HR: mobile 9, landline 1–5/7
                "HRV" => first is '1' or '2' or '3' or '4' or '5' or '7' or '9',

                // SI: mobile 3/4/5/6/7, landline 1–5/8
                "SVN" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // RS: mobile 6, landline 1–3/5/8
                "SRB" => first is '1' or '2' or '3' or '5' or '6' or '8',

                // BA: mobile 6, landline 3/4/5/7
                "BIH" => first is '3' or '4' or '5' or '6' or '7',

                // MK: mobile 7, landline 2/3/4/5
                "MKD" => first is '2' or '3' or '4' or '5' or '7',

                // ME: mobile 6/7/8, landline 2/3/4/5
                "MNE" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // AL: mobile 6/7, landline 2/3/4/5/8/9
                "ALB" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // MD: mobile 6/7, landline 2/3/4/5/8/9
                "MDA" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // UA: mobile 9/6/7, landline 3/4/5/8
                "UKR" => first is '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // BY: mobile 2/3/4/5, landline 1/7/8/9
                "BLR" => first is '1' or '2' or '3' or '4' or '5' or '7' or '8' or '9',

                // RU / KZ: mobile 9, landline 3/4/5/8
                "RUS" or "KAZ" => first is '3' or '4' or '5' or '8' or '9',

                // EE: mobile 5/8, landline 3/4/6/7
                "EST" => first is '3' or '4' or '5' or '6' or '7' or '8',

                // LV: mobile 2, landline 6
                "LVA" => first is '2' or '6',

                // LT: mobile 6, landline 3/4/5/7/8
                "LTU" => first is '3' or '4' or '5' or '6' or '7' or '8',

                // CY: mobile 9, landline 2
                "CYP" => first is '2' or '9',

                // MT: mobile 7/9, landline 2
                "MLT" => first is '2' or '7' or '9',

                // AD: mobile 3/6, landline 8
                "AND" => first is '3' or '6' or '8',

                // MC: mobile 4/6, landline 9
                "MCO" => first is '4' or '6' or '9',

                // SM: mobile 3/6, landline 0/5
                "SMR" => first is '0' or '3' or '5' or '6',

                // VA: mobile 3/6, landline 0/6
                "VAT" => first is '0' or '3' or '6',

                // LI: mobile 7, landline 2/3/4/5/6/8/9
                "LIE" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // GI: mobile 5/7, landline 2
                "GIB" => first is '2' or '5' or '7',

                // ── Oceania ───────────────────────────────────────────────────────
                // AU: mobile 4, landline 2/3/7/8/9
                "AUS" or "CCK" or "CXR"
                    => first is '2' or '3' or '4' or '7' or '8' or '9',

                // NZ: mobile 2, landline 3–9
                "NZL" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // FJ: mobile 7/9, landline 6/8
                "FJI" => first is '6' or '7' or '8' or '9',

                // PNG: mobile 7, landline 3–6/8
                "PNG" => first is '3' or '4' or '5' or '6' or '7' or '8',

                // SB: mobile 7/8, landline 2–4/6
                "SLB" => first is '2' or '3' or '4' or '6' or '7' or '8',

                // VU: mobile 5/7, landline 2/3/4/6
                "VUT" => first is '2' or '3' or '4' or '5' or '6' or '7',

                // WS: mobile 7, landline 2/3/4/6
                "WSM" => first is '2' or '3' or '4' or '6' or '7',

                // TO: mobile 7/8, landline 2
                "TON" => first is '2' or '7' or '8',

                // KI: mobile 7/9, landline 3/6
                "KIR" => first is '3' or '6' or '7' or '9',

                // NR: mobile 5, landline 4/7
                "NRU" => first is '4' or '5' or '7',

                // TV: mobile 7, landline 2
                "TUV" => first is '2' or '7',

                // PW: mobile 7, landline 2/3/4/5/6/8
                "PLW" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // FM: mobile 9, landline 3
                "FSM" => first is '3' or '9',

                // MH: mobile 4/5, landline 2/3/6/7
                "MHL" => first is '2' or '3' or '4' or '5' or '6' or '7',

                // CK: mobile 5/7/8, landline 2/3/4/6
                "COK" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // NU: mobile 5/8, landline 4/6
                "NIU" => first is '4' or '5' or '6' or '8',

                // TK: mobile 7, landline 2
                "TKL" => first is '2' or '7',

                // PN: mobile 7/8, landline 3/4/5/6/9
                "PCN" => first is '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // NF: mobile 5/8, landline 2/3/4/7/9
                "NFK" => first is '2' or '3' or '4' or '5' or '7' or '8' or '9',

                // NC: mobile 5/6/8/9, landline 2/3/4/7
                "NCL" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // PF: mobile 8/9, landline 4/5/6/7
                "PYF" => first is '4' or '5' or '6' or '7' or '8' or '9',

                // WF: mobile 7/8, landline 2/6/9
                "WLF" => first is '2' or '6' or '7' or '8' or '9',

                // ── Latin America & Caribbean ─────────────────────────────────────
                // MX: mobile 1 (embedded), all starts 2–9
                "MEX" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // BR: mobile 9, landline 1–8 (area code first)
                "BRA" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // AR: mobile 9, landline 1–8
                "ARG" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // CL: mobile 9, landline 2–8
                "CHL" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // CO: mobile 3, landline 1/2/4/5/6/7/8
                "COL" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // PE: mobile 9, landline 1–8
                "PER" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // VE: mobile 4, landline 2/3/5/6/7
                "VEN" => first is '2' or '3' or '4' or '5' or '6' or '7',

                // EC: mobile 9, landline 2–7
                "ECU" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // BO: mobile 6/7, landline 2/3/4
                "BOL" => first is '2' or '3' or '4' or '6' or '7',

                // PY: mobile 9, landline 2–7
                "PRY" => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // UY: mobile 9, landline 2/4
                "URY" => first is '2' or '4' or '9',

                // GY: mobile 6, landline 2/3/4/5
                "GUY" => first is '2' or '3' or '4' or '5' or '6',

                // SR: mobile 7/8, landline 3/4/5
                "SUR" => first is '3' or '4' or '5' or '7' or '8',

                // GF: mobile 6/7, landline 5
                "GUF" => first is '5' or '6' or '7',

                // CR: mobile 6/7/8, landline 2
                "CRI" => first is '2' or '6' or '7' or '8',

                // PA: mobile 6, landline 2–5/7/8
                "PAN" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // NI: mobile 8, landline 2
                "NIC" => first is '2' or '8',

                // HN: mobile 3/8/9, landline 2/6
                "HND" => first is '2' or '3' or '6' or '8' or '9',

                // SV: mobile 6/7, landline 2
                "SLV" => first is '2' or '6' or '7',

                // GT: mobile 3/4/5, landline 2/6/7
                "GTM" => first is '2' or '3' or '4' or '5' or '6' or '7',

                // BZ: mobile 6, landline 2/3/4/5/7/8
                "BLZ" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8',

                // CU: mobile 5, landline 2–4/6/7
                "CUB" => first is '2' or '3' or '4' or '5' or '6' or '7',

                // HT: mobile 3/4, landline 2/5
                "HTI" => first is '2' or '3' or '4' or '5',

                // ── Africa ────────────────────────────────────────────────────────
                // ZA: mobile 6/7/8, landline 1–5/9
                "ZAF" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // EG: mobile 1, landline 2–9
                "EGY" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // MA / EH: mobile 6/7, landline 5
                "MAR" or "ESH" => first is '5' or '6' or '7',

                // DZ: mobile 5/6/7, landline 2–4/9
                "DZA" => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // TN: mobile 2/4/5/9, landline 7
                "TUN" => first is '2' or '4' or '5' or '7' or '9',

                // LY: mobile 9, landline 2–7
                "LBY" => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // SD / SS: mobile 9, landline 1–6
                "SDN" or "SSD" => first is '1' or '2' or '3' or '4' or '5' or '6' or '9',

                // ET: mobile 9, landline 1–5/8
                "ETH" => first is '1' or '2' or '3' or '4' or '5' or '8' or '9',

                // KE: mobile 7, landline 2/4/5/6
                "KEN" => first is '1' or '2' or '4' or '5' or '6' or '7',

                // TZ: mobile 6/7, landline 2
                "TZA" => first is '2' or '6' or '7',

                // UG: mobile 7, landline 2/3/4/5/6
                "UGA" => first is '2' or '3' or '4' or '5' or '6' or '7',

                // RW: mobile 7, landline 2/3
                "RWA" => first is '2' or '3' or '7',

                // BI: mobile 6/7, landline 2
                "BDI" => first is '2' or '6' or '7',

                // NG: mobile 7/8/9, landline 1–6
                "NGA" => first is '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // GH: mobile 2/5, landline 3
                "GHA" => first is '2' or '3' or '5',

                // CI: mobile 0 (kept), landline 2
                "CIV" => first is '0' or '2',

                // SN: mobile 7, landline 3/8/9
                "SEN" => first is '3' or '7' or '8' or '9',

                // CM: mobile 6, landline 2/3/4/5/7/8/9
                "CMR" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // CD / CG: mobile 8/9, landline 1–6
                "COD" or "COG"
                    => first is '1' or '2' or '3' or '4' or '5' or '6' or '8' or '9',

                // AO: mobile 9, landline 2
                "AGO" => first is '2' or '9',

                // MZ: mobile 8, landline 2
                "MOZ" => first is '2' or '8',

                // ZM: mobile 9, landline 2
                "ZMB" => first is '2' or '9',

                // ZW: mobile 7, landline 2
                "ZWE" => first is '2' or '7',

                // BW: mobile 7, landline 3/4/5/6
                "BWA" => first is '3' or '4' or '5' or '6' or '7',

                // NA: mobile 8, landline 6
                "NAM" => first is '6' or '8',

                // MW: mobile 8/9, landline 1/2
                "MWI" => first is '1' or '2' or '8' or '9',

                // MG: mobile 3, landline 2
                "MDG" => first is '2' or '3',

                // MU: mobile 5, landline 2/4/6/8/9
                "MUS" => first is '2' or '4' or '5' or '6' or '8' or '9',

                // RE / YT: mobile 6/7, landline 2/3/4/5/8/9
                "REU" or "MYT"
                    => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',

                // SC: mobile 2, landline 4
                "SYC" => first is '2' or '4',

                // KM: mobile 3/4, landline 7
                "COM" => first is '3' or '4' or '7',

                // DJ: mobile 7, landline 2
                "DJI" => first is '2' or '7',

                // SO: mobile 6, landline 1–5
                "SOM" => first is '1' or '2' or '3' or '4' or '5' or '6',

                // ER: mobile 7, landline 1
                "ERI" => first is '1' or '7',

                // GA: mobile 6/7, landline 1
                "GAB" => first is '1' or '6' or '7',

                // GQ: mobile 2/5, landline 3/6/8/9
                "GNQ" => first is '2' or '3' or '5' or '6' or '8' or '9',

                // CF: mobile 7, landline 2
                "CAF" => first is '2' or '7',

                // TD: mobile 6/9, landline 2
                "TCD" => first is '2' or '6' or '9',

                // NE: mobile 8/9, landline 2
                "NER" => first is '2' or '8' or '9',

                // ML: mobile 6/7/8/9, landline 2
                "MLI" => first is '2' or '6' or '7' or '8' or '9',

                // BF: mobile 5/6/7, landline 2
                "BFA" => first is '2' or '5' or '6' or '7',

                // BJ: mobile 4/6/9, landline 2
                "BEN" => first is '2' or '4' or '6' or '9',

                // TG: mobile 7/9, landline 2
                "TGO" => first is '2' or '7' or '9',

                // GN: mobile 6, landline 3
                "GIN" => first is '3' or '6',

                // GW: mobile 9, landline 4
                "GNB" => first is '4' or '9',

                // SL: mobile 2/3/7/8/9, landline 2
                "SLE" => first is '2' or '3' or '7' or '8' or '9',

                // LR: mobile 4/5/7/8/9, landline 2
                "LBR" => first is '2' or '4' or '5' or '7' or '8' or '9',

                // GM: mobile 2/3/5/6/7/9, landline 4
                "GMB" => first is '2' or '3' or '4' or '5' or '6' or '7' or '9',

                // CV: mobile 5/9, landline 2
                "CPV" => first is '2' or '5' or '9',

                // ST: mobile 9, landline 2
                "STP" => first is '2' or '9',

                // MR: mobile 2/3/4, landline 4
                "MRT" => first is '2' or '3' or '4',

                // LS: mobile 5/6, landline 2
                "LSO" => first is '2' or '5' or '6',

                // SZ: mobile 7, landline 2
                "SWZ" => first is '2' or '7',

                // SH: mobile 5/6, landline 2
                "SHN" => first is '2' or '5' or '6',

                // IO: mobile 3/8, landline 3
                "IOT" => first is '3' or '8',

                // ── Special / remote territories ─────────────────────────────────
                "ATA" => true,     // no fixed format
                "ATF" => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',
                "SGS" => true,
                "FLK" => true,
                "SPM" => first is '4' or '5' or '6' or '7' or '8' or '9',
                "BLM" or "MAF" or "GLP" or "MTQ"
                    => first is '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9',
                "CUW" or "BES" => first is '5' or '6' or '7' or '8' or '9',
                "ABW" => first is '5' or '6' or '7' or '8' or '9',

                // ── Fallback: no leading-digit rule, accept anything ─────────────
                _ => true,
            };
        }

        private bool IsValidPhone()
        {
            if (string.IsNullOrEmpty(selectedPrefix)) return false;
            if (string.IsNullOrEmpty(bodyDigits)) return false;

            var (min, max) = GetBodyLengthRange();
            if (bodyDigits.Length < min || bodyDigits.Length > max) return false;

            if (!IsValidLeadingDigit()) return false;

            // E.164 total cap (country code + national number ≤ 15 digits)
            if (selectedPrefix.Length + bodyDigits.Length > 15) return false;

            return true;
        }

        private void ToggleDropdown()
        {
            showDropdown = !showDropdown;
            if (showDropdown) countrySearch = string.Empty;
        }

        private void SelectCountry(CountryInfo c)
        {
            if (selectedPrefix != c.DialCode || selectedIso != c.Iso3)
            {
                bodyDigits = string.Empty;
            }
            selectedPrefix = c.DialCode;
            selectedIso = c.Iso3;
            showDropdown = false;
            hasSelectedCountry = true;
            countrySearch = string.Empty;
        }

        private void ConfirmCountry(CountryInfo c)
        {
            selectedPrefix = c.DialCode;
            selectedIso = c.Iso3;
            bodyDigits = string.Empty;
            hasSelectedCountry = true;
            countrySearch = string.Empty;
        }

        private string GetFormattedDisplay()
        {
            if (string.IsNullOrEmpty(bodyDigits))
                return selectedPrefix;             

            return $"({selectedPrefix}){bodyDigits}";
        }

        private void AppendDigit(string digit)
        {
            showDropdown = false;
            var (_, max) = GetBodyLengthRange();
            if (bodyDigits.Length >= max) return;
            bodyDigits += digit;
        }

        private void ClearDigits()
        {
            showDropdown = false;
            bodyDigits = string.Empty;
        }

        private void BackspaceDigit()
        {
            showDropdown = false;
            if (!string.IsNullOrEmpty(bodyDigits))
                bodyDigits = bodyDigits[..^1];
        }

        private async Task Save()
        {
            if (!IsValidPhone())
                return;

            var finalValue = selectedPrefix + bodyDigits;
            showDropdown = false;
            IsOpen = false;

            await IsOpenChanged.InvokeAsync(false);
            await PhoneNumberChanged.InvokeAsync(finalValue);
            await OnSave.InvokeAsync(finalValue);
            await OnClose.InvokeAsync();
        }

        private async Task Close()
        {
            showDropdown = false;
            IsOpen = false;

            await IsOpenChanged.InvokeAsync(false);
            await OnClose.InvokeAsync();
        }

        // Helper class
        private record CountryInfo(string Iso3, string Name, string DialCode, string Flag);
    }
}