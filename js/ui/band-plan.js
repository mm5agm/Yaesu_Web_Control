// Band segment data for IARU Region 1, Region 2, Region 3, and Japan.
// Frequencies in Hz. Each entry gives the representative dial frequency and
// the mode string used by both apps (YWC's CatMessageDispatcher mode names;
// IWC's CivRadioController takes the same vocabulary, e.g. 'CW-U', 'DATA-U',
// 'RTTY-L', 'LSB', 'USB', and maps it to CI-V bytes).
//
// Shared by YWC and IWC (core/js/ui); merged 2026-12-10.
//
// Region 1 = Europe, Africa, Middle East, Northern Asia (IARU R1 band plan)
// Region 2 = Americas (IARU R2; USA FCC Part 97 used as primary reference)
// Region 3 = Asia-Pacific excluding Japan (IARU R3 band plan)
// Japan    = JARL band plan (differs from IARU R3 in several key areas)
//
// FT8 frequencies (14.074, 7.074 etc.) are the same worldwide regardless of region.
// Differences are mainly in the SSB segment start, 80m/40m phone calling areas,
// and 60m allocations.
//
// RTTY is RTTY-L on every band, not USB-style RTTY-U above 10 MHz. On the
// FTdx101MP the dial sits on the upper tone in both modes, so RTTY-U hands the
// radio's decoder amateur RTTY with mark and space swapped and it prints
// rubbish. Seen in CQ WW RTTY on 20m, 2026-09-26. On the IC-7300 'RTTY-L' is
// plain RTTY (CI-V 04) and 'RTTY-U' is RTTY-R (08), so the same rule holds:
// measured on the bench 2026-09-24, normal RTTY puts space above mark.

export const BAND_PLANS = {
    Region1: {
        '160m': {
            CW:   { freq:  1820000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  1840000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq:  1850000, mode: 'LSB',     label: 'SSB' }
        },
        '80m': {
            CW:   { freq:  3520000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  3573000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq:  3580000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq:  3690000, mode: 'LSB',     label: 'SSB' }
        },
        '60m': {
            // IARU R1 secondary allocation 5351.5–5366.5 kHz (WRC-15).
            // Individual countries within R1 have their own channel plans;
            // these entries cover the standard FT8 spot and mid-band USB.
            FT8:  { freq:  5357000, mode: 'USB',     label: 'FT8' },
            USB:  { freq:  5362000, mode: 'USB',     label: 'USB' }
        },
        '40m': {
            CW:   { freq:  7020000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  7074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq:  7040000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq:  7090000, mode: 'LSB',     label: 'SSB' }
        },
        '30m': {
            CW:   { freq: 10115000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 10136000, mode: 'DATA-U',  label: 'FT8' }
        },
        '20m': {
            CW:   { freq: 14025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 14074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 14080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 14225000, mode: 'USB',     label: 'SSB' }
        },
        '17m': {
            CW:   { freq: 18080000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 18100000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 18130000, mode: 'USB',     label: 'SSB' }
        },
        '15m': {
            CW:   { freq: 21025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 21074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 21080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 21280000, mode: 'USB',     label: 'SSB' }
        },
        '12m': {
            CW:   { freq: 24895000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 24915000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 24940000, mode: 'USB',     label: 'SSB' }
        },
        '10m': {
            CW:   { freq: 28025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 28074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 28080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 28500000, mode: 'USB',     label: 'SSB' }
        },
        '6m': {
            CW:   { freq: 50050000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 50313000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 50150000, mode: 'USB',     label: 'SSB' }
        },
        '4m': {
            // 70 MHz band; available in many Region 1 countries
            CW:   { freq: 70050000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 70154000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 70200000, mode: 'USB',     label: 'SSB' }
        },
        '2m': {
            // IARU R1 VHF Managers Handbook centres of activity: SSB 144.300 / 432.200, FM simplex calling 145.500 / 433.500.
            CW:   { freq: 144050000, mode: 'CW-U',    label: 'CW' },
            FT8:  { freq: 144174000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 144300000, mode: 'USB',     label: 'SSB' },
            FM:   { freq: 145500000, mode: 'FM',      label: 'FM' }
        },
        '70cm': {
            CW:   { freq: 432050000, mode: 'CW-U',    label: 'CW' },
            FT8:  { freq: 432174000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 432200000, mode: 'USB',     label: 'SSB' },
            FM:   { freq: 433500000, mode: 'FM',      label: 'FM' }
        }
    },

    Region2: {
        '160m': {
            CW:   { freq:  1820000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  1840000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq:  1850000, mode: 'LSB',     label: 'SSB' }
        },
        '80m': {
            CW:   { freq:  3510000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  3573000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq:  3800000, mode: 'LSB',     label: 'SSB' }
        },
        '60m': {
            // USA FCC Part 97 channels (primary R2 reference; dial frequencies shown)
            CH1:  { freq:  5330500, mode: 'USB',     label: '5.331' },
            CH2:  { freq:  5346500, mode: 'USB',     label: '5.347' },
            CH3:  { freq:  5357000, mode: 'USB',     label: '5.357' },
            CH4:  { freq:  5371500, mode: 'USB',     label: '5.372' },
            CH5:  { freq:  5403500, mode: 'USB',     label: '5.404' }
        },
        '40m': {
            CW:   { freq:  7010000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  7074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq:  7080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq:  7200000, mode: 'LSB',     label: 'SSB' }
        },
        '30m': {
            CW:   { freq: 10115000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 10136000, mode: 'DATA-U',  label: 'FT8' }
        },
        '20m': {
            CW:   { freq: 14025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 14074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 14080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 14225000, mode: 'USB',     label: 'SSB' }
        },
        '17m': {
            CW:   { freq: 18080000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 18100000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 18130000, mode: 'USB',     label: 'SSB' }
        },
        '15m': {
            CW:   { freq: 21025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 21074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 21080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 21300000, mode: 'USB',     label: 'SSB' }
        },
        '12m': {
            CW:   { freq: 24895000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 24915000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 24940000, mode: 'USB',     label: 'SSB' }
        },
        '10m': {
            CW:   { freq: 28025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 28074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 28080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 28500000, mode: 'USB',     label: 'SSB' }
        },
        '6m': {
            CW:   { freq: 50050000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 50313000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 50125000, mode: 'USB',     label: 'SSB' }
        },
        '2m': {
            // ARRL band plan: SSB calling 144.200 / 432.100, FM simplex calling 146.520 / 446.000.
            CW:   { freq: 144050000, mode: 'CW-U',    label: 'CW' },
            FT8:  { freq: 144174000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 144200000, mode: 'USB',     label: 'SSB' },
            FM:   { freq: 146520000, mode: 'FM',      label: 'FM' }
        },
        '70cm': {
            CW:   { freq: 432050000, mode: 'CW-U',    label: 'CW' },
            SSB:  { freq: 432100000, mode: 'USB',     label: 'SSB' },
            FT8:  { freq: 432174000, mode: 'DATA-U',  label: 'FT8' },
            FM:   { freq: 446000000, mode: 'FM',      label: 'FM' }
        }
        // No 4m (70 MHz) allocation in Region 2
    },

    Region3: {
        '160m': {
            CW:   { freq:  1820000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  1840000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq:  1850000, mode: 'LSB',     label: 'SSB' }
        },
        '80m': {
            // R3 phone segment starts higher than R1 (~3700–3900 kHz)
            CW:   { freq:  3520000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  3573000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq:  3580000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq:  3770000, mode: 'LSB',     label: 'SSB' }
        },
        '60m': {
            // WRC-15 secondary 5351.5–5366.5 kHz; access varies by country in R3
            FT8:  { freq:  5357000, mode: 'USB',     label: 'FT8' },
            USB:  { freq:  5362000, mode: 'USB',     label: 'USB' }
        },
        '40m': {
            // R3 phone segment 7100–7300 kHz
            CW:   { freq:  7020000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  7074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq:  7040000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq:  7100000, mode: 'LSB',     label: 'SSB' }
        },
        '30m': {
            CW:   { freq: 10115000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 10136000, mode: 'DATA-U',  label: 'FT8' }
        },
        '20m': {
            CW:   { freq: 14025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 14074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 14080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 14225000, mode: 'USB',     label: 'SSB' }
        },
        '17m': {
            CW:   { freq: 18080000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 18100000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 18130000, mode: 'USB',     label: 'SSB' }
        },
        '15m': {
            CW:   { freq: 21025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 21074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 21080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 21290000, mode: 'USB',     label: 'SSB' }
        },
        '12m': {
            CW:   { freq: 24895000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 24915000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 24940000, mode: 'USB',     label: 'SSB' }
        },
        '10m': {
            CW:   { freq: 28025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 28074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 28080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 28500000, mode: 'USB',     label: 'SSB' }
        },
        '6m': {
            CW:   { freq: 50050000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 50313000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 50150000, mode: 'USB',     label: 'SSB' }
        },
        '2m': {
            // WIA (VK) as the reference: SSB calling 144.100 / 432.100, FM calling 146.500 / 439.000. Other R3 countries differ; edit bandplan.default.json.
            CW:   { freq: 144050000, mode: 'CW-U',    label: 'CW' },
            SSB:  { freq: 144100000, mode: 'USB',     label: 'SSB' },
            FT8:  { freq: 144174000, mode: 'DATA-U',  label: 'FT8' },
            FM:   { freq: 146500000, mode: 'FM',      label: 'FM' }
        },
        '70cm': {
            CW:   { freq: 432050000, mode: 'CW-U',    label: 'CW' },
            SSB:  { freq: 432100000, mode: 'USB',     label: 'SSB' },
            FT8:  { freq: 432174000, mode: 'DATA-U',  label: 'FT8' },
            FM:   { freq: 439000000, mode: 'FM',      label: 'FM' }
        }
        // No 4m (70 MHz) allocation in Region 3
    },

    Japan: {
        '160m': {
            // JA primary allocation 1810–1825 kHz (CW/narrow); phone on 1907.5–1912.5 kHz
            CW:   { freq:  1820000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  1840000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq:  1908000, mode: 'LSB',     label: 'SSB (1.9M)' }
        },
        '80m': {
            // JA phone segment ~3700–3800 kHz
            CW:   { freq:  3520000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  3573000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq:  3740000, mode: 'LSB',     label: 'SSB' }
        },
        // No 60m secondary allocation in Japan
        '40m': {
            // JA phone segment 7100–7200 kHz
            CW:   { freq:  7025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq:  7074000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq:  7100000, mode: 'LSB',     label: 'SSB' }
        },
        '30m': {
            CW:   { freq: 10115000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 10136000, mode: 'DATA-U',  label: 'FT8' }
        },
        '20m': {
            CW:   { freq: 14025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 14074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 14080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 14225000, mode: 'USB',     label: 'SSB' }
        },
        '17m': {
            CW:   { freq: 18080000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 18100000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 18130000, mode: 'USB',     label: 'SSB' }
        },
        '15m': {
            CW:   { freq: 21025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 21074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 21080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 21290000, mode: 'USB',     label: 'SSB' }
        },
        '12m': {
            CW:   { freq: 24895000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 24915000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 24940000, mode: 'USB',     label: 'SSB' }
        },
        '10m': {
            CW:   { freq: 28025000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 28074000, mode: 'DATA-U',  label: 'FT8' },
            RTTY: { freq: 28080000, mode: 'RTTY-L',  label: 'RTTY' },
            SSB:  { freq: 28500000, mode: 'USB',     label: 'SSB' }
        },
        '6m': {
            CW:   { freq: 50050000, mode: 'CW-U',   label: 'CW' },
            FT8:  { freq: 50313000, mode: 'DATA-U',  label: 'FT8' },
            SSB:  { freq: 50150000, mode: 'USB',     label: 'SSB' }
        },
        '2m': {
            // JARL FM calling 145.00 / 433.00. Only CW and FM until the JARL SSB and FT8 spots are confirmed.
            CW:   { freq: 144050000, mode: 'CW-U',    label: 'CW' },
            FM:   { freq: 145000000, mode: 'FM',      label: 'FM' }
        },
        '70cm': {
            CW:   { freq: 430050000, mode: 'CW-U',    label: 'CW' },
            FM:   { freq: 433000000, mode: 'FM',      label: 'FM' }
        }
        // No 4m (70 MHz) allocation in Japan
    }
};

// Backward-compatibility aliases: settings saved when the options were "UK" and "USA"
// continue to resolve to the correct plan without requiring a manual settings update.
BAND_PLANS.UK  = BAND_PLANS.Region1;
BAND_PLANS.USA = BAND_PLANS.Region2;

// ── Per-region band envelopes ────────────────────────────────────────────────
//
// Lower/upper frequency limits for each amateur band, in Hz. Drawn as red
// dashed guard-rail lines on the spectrum so operators see at a glance when
// they tune outside their region's amateur allocation.
//
// Sources:
//   Region 1   — IARU R1 + RSGB (UK) for HF; UK figures for 4m/6m where R1
//                varies by country
//   Region 2   — FCC Part 97 (USA)
//   Region 3   — IARU R3 (varies by country; uses representative limits)
//   Japan      — JARL band plan
//
// Where bands are internally fragmented (Japan 160m and 80m have multiple
// non-contiguous sub-bands), we ship a single broad envelope from the lowest
// sub-band's start to the highest sub-band's end. The operator's own local
// regulator's plan is the authority — these markers are a guide, not legal
// advice.
//
// Externalising this data to a JSON file in the install folder is on the
// roadmap for the next release so corrections can ship without an app update.
export const BAND_EDGES = {
    Region1: [
        { name: '160m', lo:   1810000, hi:   2000000 },
        { name:  '80m', lo:   3500000, hi:   3800000 },
        { name:  '60m', lo:   5351500, hi:   5366500 },
        { name:  '40m', lo:   7000000, hi:   7200000 },
        { name:  '30m', lo:  10100000, hi:  10150000 },
        { name:  '20m', lo:  14000000, hi:  14350000 },
        { name:  '17m', lo:  18068000, hi:  18168000 },
        { name:  '15m', lo:  21000000, hi:  21450000 },
        { name:  '12m', lo:  24890000, hi:  24990000 },
        { name:  '10m', lo:  28000000, hi:  29700000 },
        { name:   '6m', lo:  50000000, hi:  52000000 },
        { name:   '4m', lo:  70000000, hi:  70500000 },
        { name:   '2m', lo: 144000000, hi: 146000000 },
        { name: '70cm', lo: 430000000, hi: 440000000 },
        { name: '23cm', lo: 1240000000, hi: 1300000000 },
    ],
    Region2: [
        { name: '160m', lo:   1800000, hi:   2000000 },
        { name:  '80m', lo:   3500000, hi:   4000000 },
        { name:  '60m', lo:   5330500, hi:   5403500 },
        { name:  '40m', lo:   7000000, hi:   7300000 },
        { name:  '30m', lo:  10100000, hi:  10150000 },
        { name:  '20m', lo:  14000000, hi:  14350000 },
        { name:  '17m', lo:  18068000, hi:  18168000 },
        { name:  '15m', lo:  21000000, hi:  21450000 },
        { name:  '12m', lo:  24890000, hi:  24990000 },
        { name:  '10m', lo:  28000000, hi:  29700000 },
        { name:   '6m', lo:  50000000, hi:  54000000 },
        { name:   '2m', lo: 144000000, hi: 148000000 },
        { name: '70cm', lo: 420000000, hi: 450000000 },
        { name: '23cm', lo: 1240000000, hi: 1300000000 },
        // No 4m allocation in Region 2.
    ],
    Region3: [
        { name: '160m', lo:   1800000, hi:   2000000 },
        { name:  '80m', lo:   3500000, hi:   3900000 },
        { name:  '60m', lo:   5351500, hi:   5366500 },
        { name:  '40m', lo:   7000000, hi:   7300000 },
        { name:  '30m', lo:  10100000, hi:  10150000 },
        { name:  '20m', lo:  14000000, hi:  14350000 },
        { name:  '17m', lo:  18068000, hi:  18168000 },
        { name:  '15m', lo:  21000000, hi:  21450000 },
        { name:  '12m', lo:  24890000, hi:  24990000 },
        { name:  '10m', lo:  28000000, hi:  29700000 },
        { name:   '6m', lo:  50000000, hi:  54000000 },
        { name:   '2m', lo: 144000000, hi: 148000000 },
        { name: '70cm', lo: 430000000, hi: 440000000 },
        { name: '23cm', lo: 1240000000, hi: 1300000000 },
        // No 4m allocation in Region 3.
    ],
    Japan: [
        // 160m in Japan is fragmented: CW/narrow 1810–1825 kHz and phone
        // 1907.5–1912.5 kHz. We ship one envelope spanning both sub-bands;
        // operators know the in-between gap is non-amateur.
        { name: '160m', lo:   1810000, hi:   1912500 },
        // 80m in Japan is also fragmented (multiple phone segments between
        // 3535 and 3805 kHz). Envelope captures the legal range.
        { name:  '80m', lo:   3500000, hi:   3805000 },
        // No 60m allocation in Japan.
        { name:  '40m', lo:   7000000, hi:   7200000 },
        { name:  '30m', lo:  10100000, hi:  10150000 },
        { name:  '20m', lo:  14000000, hi:  14350000 },
        { name:  '17m', lo:  18068000, hi:  18168000 },
        { name:  '15m', lo:  21000000, hi:  21450000 },
        { name:  '12m', lo:  24890000, hi:  24990000 },
        { name:  '10m', lo:  28000000, hi:  29700000 },
        { name:   '6m', lo:  50000000, hi:  54000000 },
        { name:   '2m', lo: 144000000, hi: 146000000 },
        { name: '70cm', lo: 430000000, hi: 440000000 },
        { name: '23cm', lo: 1240000000, hi: 1300000000 },
        // No 4m allocation in Japan.
    ],
};
BAND_EDGES.UK  = BAND_EDGES.Region1;
BAND_EDGES.USA = BAND_EDGES.Region2;

// ── The operator's JSON overlay, across duplicate copies of this module ─────
//
// A module's identity is its full URL, query string included, and this file is
// imported under three of them: `?v=<AppVersion>` from Index.cshtml, `?v=1`
// from spectrum-panel.js and dx-spots-panel.js, and bare from
// keyboard-shortcuts.js. The browser therefore evaluates it three times and
// each copy owns its own BAND_PLANS / BAND_EDGES.
//
// Today that is harmless -- the other copies are imported only for modeForHz
// and autoModeForHz (which just wraps it),
// which is hard-coded and reads neither table. It stops being harmless the
// moment a module imports segmentForHz, BAND_EDGES or getSegments, because
// loadBandPlanFromServer() would overlay the operator's bandplan.default.json
// onto Index's copy alone and the others would silently go on using the shipped
// defaults. That is a bug with no symptom at the point it is written, so it is
// closed here rather than waited for. The same shape did bite the tuning step
// on 2026-09-20 -- see ui/tuning-step.js.
//
// Each copy keeps its OWN shipped tables and registers them. Adopting another
// copy's objects would be simpler, but it lets a stale cached copy win on
// upgrade: `?v=1` is the same URL release after release, so it can come from
// the browser cache while the versioned URL is fresh.
const bandPlanCopies = (globalThis.__rwcBandPlanCopies ??= []);
const thisBandPlanCopy = { plans: BAND_PLANS, edges: BAND_EDGES };
bandPlanCopies.push(thisBandPlanCopy);

function applyBandPlanOverlay(data, copy) {
    if (data?.bandPlans && typeof data.bandPlans === 'object') {
        for (const key of Object.keys(copy.plans)) delete copy.plans[key];
        Object.assign(copy.plans, data.bandPlans);
        copy.plans.UK  = copy.plans.Region1;
        copy.plans.USA = copy.plans.Region2;
    }
    if (data?.bandEdges && typeof data.bandEdges === 'object') {
        for (const key of Object.keys(copy.edges)) delete copy.edges[key];
        Object.assign(copy.edges, data.bandEdges);
        copy.edges.UK  = copy.edges.Region1;
        copy.edges.USA = copy.edges.Region2;
    }
}

// A copy evaluated after the fetch has already finished still needs the data.
if (globalThis.__rwcBandPlanOverlay) {
    applyBandPlanOverlay(globalThis.__rwcBandPlanOverlay, thisBandPlanCopy);
}

// ── Nearest band ────────────────────────────────────────────────────────────
//
// Answers a different question to the tables above: not "may I transmit here"
// but "which band was the operator aiming at". Used to mark a band button red
// when the radio is outside every allocation in the operator's region — a UK
// operator on 3.9 MHz is unmistakably *at* 80m, just not legally on it, and a
// band grid with nothing lit at all doesn't say that.
//
// Distance is measured to the nearest edge of each band, so it works the same
// whether the operator has drifted off the top of a band or off the bottom.
// (An earlier attempt used a worldwide band envelope and only ever caught the
// top: for nearly every band the worldwide *lower* edge is the same as the
// region's, so tuning below a band fell outside the envelope and matched
// nothing at all.)
//
// Never use this to decide whether transmitting is permitted — a returned band
// name means the opposite, that the frequency is NOT inside it. `edges` should
// be BAND_EDGES resolved to the configured region; that is the authority.
export function nearestBandForHz(hz, edges) {
    if (!hz || hz <= 0 || !Array.isArray(edges) || edges.length === 0) return null;

    let best = null;
    let bestDistance = Infinity;
    for (const band of edges) {
        if (typeof band?.lo !== 'number' || typeof band?.hi !== 'number') continue;
        // Zero inside the band, otherwise the gap to the closer edge.
        const distance = hz < band.lo ? band.lo - hz
                       : hz > band.hi ? hz - band.hi
                       : 0;
        if (distance < bestDistance) {
            bestDistance = distance;
            best = band.name;
        }
    }
    return best;
}

// ── External JSON override ──────────────────────────────────────────────────
//
// The hardcoded BAND_PLANS / BAND_EDGES above are the shipped defaults — they
// always work, even if the JSON file is missing, corrupt, or fails to fetch.
//
// At startup, Index.cshtml calls loadBandPlanFromServer() to overlay updates
// from /bandplan.default.json (sitting in the install folder). Operators who
// notice the RSGB / FCC / JARL has tweaked a band plan can drop in an updated
// JSON file without waiting for an app release — restart the app and the new
// data takes effect. The format is documented in the file's _comment field.
//
// We mutate BAND_PLANS / BAND_EDGES in place rather than re-exporting so
// existing consumers (Index.cshtml's `BAND_PLANS[region]` access pattern,
// segmentForHz, getSegments, etc.) pick up the new values automatically -- in
// every copy of this module the page has loaded, not just the one that fetched.
export async function loadBandPlanFromServer() {
    try {
        // Cache-bust on the URL so users dropping in an updated JSON see it
        // immediately on next reload rather than the browser's cached copy.
        const res = await fetch('/bandplan.default.json?t=' + Date.now());
        if (!res.ok) return false;
        const data = await res.json();

        // Remembered, then applied to every copy of this module the page has
        // loaded -- and to any copy evaluated later. See the note by BAND_EDGES.
        globalThis.__rwcBandPlanOverlay = data;
        for (const copy of bandPlanCopies) applyBandPlanOverlay(data, copy);
        return true;
    } catch {
        // Network failure / bad JSON — keep the hardcoded defaults.
        return false;
    }
}

export function getSegments(bandPlan, band) {
    const plan = BAND_PLANS[bandPlan] || BAND_PLANS['Region1'];
    return plan[band] || null;
}

/**
 * The band-edge entry for a named band in a given region, or null.
 * Segments are activity centres with no upper bound of their own, so the
 * edges are what stops the top segment claiming everything above it.
 */
export function edgeForBand(bandPlan, band) {
    const edges = BAND_EDGES[bandPlan] || BAND_EDGES['Region1'];
    if (!Array.isArray(edges) || !band) return null;
    const wanted = band.toLowerCase();
    return edges.find(e => typeof e?.name === 'string' && e.name.toLowerCase() === wanted) || null;
}

/**
 * Which segment of the given band contains the given frequency.
 * Each segment "owns" from its representative frequency up to (but not
 * including) the next segment's frequency, in ascending order. Returns the
 * segment key (e.g. "FT8", "SSB") or null if the band isn't in the plan
 * or the frequency is outside the band's edges in this region.
 *
 * Used to keep the per-VFO Segment dropdown showing the segment the
 * operator is currently in, even when they tune via the spectrum or
 * the radio's front-panel knob instead of picking from the dropdown.
 */
export function segmentForHz(bandPlan, band, hz) {
    const segments = getSegments(bandPlan, band);
    if (!segments) return null;
    // Segments have a lower bound but no upper one, so without this check
    // the highest segment would keep claiming the frequency however far
    // above the band the operator tunes. Out of band is not a segment.
    const edge = edgeForBand(bandPlan, band);
    if (edge && (hz < edge.lo || hz > edge.hi)) return null;
    // Sort segment keys by frequency ascending so we can pick the last one
    // whose freq <= hz. Object key order in modern JS is insertion order,
    // which is already ascending in the band-plan data, but sort
    // defensively in case the data is edited.
    const ordered = Object.entries(segments).sort((a, b) => a[1].freq - b[1].freq);
    let match = null;
    for (const [key, seg] of ordered) {
        if (typeof seg.freq !== 'number') continue;
        if (hz >= seg.freq) match = key;
        else break;
    }
    // Inside the band but below the lowest segment: default to the first
    // (lowest-freq) segment. On HF that's typically CW — and 14.010 MHz is
    // still in the 20 m CW sub-band even though it's below the CW watering
    // hole at 14.025. Without this fallback the dropdown would go blank for
    // frequencies between the band edge and the first activity centre.
    // The edge check above has already rejected genuinely-below-band, so
    // this only ever fires for frequencies the operator may actually use.
    if (match === null && ordered.length > 0) match = ordered[0][0];
    return match;
}

/**
 * Best-guess radio mode for a given frequency, based on the usual amateur
 * sub-band assignments. Used when the operator clicks a new frequency on the
 * spectrum so the mode follows them without a separate mode-button press.
 *
 * One table for all regions, with Region 2 (the Americas) overrides where
 * the US band plan keeps phone out of the low end: CW and data only below
 * 7.125, 14.150, 21.200 and 28.300 MHz, so a CW spot there must not turn
 * into SSB (Rick W2JAZ, Log4OM, 2026-12-07). The region is the operator's
 * Settings > Band Plan, rendered into the page as window.bandPlan; a page
 * that doesn't render it gets the Region 1 table. The 60m channels return
 * USB because every region uses USB on 5 MHz.
 *
 * Returns one of the mode names accepted by window.setMode() (LSB, USB, CW-U,
 * DATA-U, FM, AM). Returns null for frequencies outside known amateur
 * bands so the caller can decide not to change mode.
 */
export function modeForHz(hz, region = globalThis.bandPlan) {
    const khz = hz / 1000;
    if (region === 'Region2' || region === 'USA') {
        if (khz >= 7100  && khz < 7125)  return 'CW-U';
        if (khz >= 14099 && khz < 14150) return 'CW-U';
        if (khz >= 21149 && khz < 21200) return 'CW-U';
        if (khz >= 28190 && khz < 28300) return 'CW-U';
    }
    // 160m
    if (khz >= 1800 && khz < 1838) return 'CW-U';
    if (khz >= 1838 && khz < 1843) return 'DATA-U';   // FT8 1840
    if (khz >= 1843 && khz < 2000) return 'LSB';
    // 80m
    if (khz >= 3500 && khz < 3570) return 'CW-U';
    if (khz >= 3570 && khz < 3620) return 'DATA-U';   // FT8 3573, FT4 3575
    if (khz >= 3620 && khz < 4000) return 'LSB';
    // 60m — USB worldwide
    if (khz >= 5250 && khz < 5450) return 'USB';
    // 40m
    if (khz >= 7000 && khz < 7040) return 'CW-U';
    if (khz >= 7040 && khz < 7100) return 'DATA-U';   // FT4 7047, FT8 7074
    if (khz >= 7100 && khz < 7300) return 'LSB';
    // 30m — CW + digital only
    if (khz >= 10100 && khz < 10130) return 'CW-U';
    if (khz >= 10130 && khz < 10150) return 'DATA-U'; // FT8 10136, FT4 10140
    // 20m
    if (khz >= 14000 && khz < 14070) return 'CW-U';
    if (khz >= 14070 && khz < 14099) return 'DATA-U'; // FT8 14074, RTTY 14080
    if (khz >= 14099 && khz < 14350) return 'USB';
    // 17m
    if (khz >= 18068 && khz < 18095) return 'CW-U';
    if (khz >= 18095 && khz < 18109) return 'DATA-U'; // FT8 18100, FT4 18104
    if (khz >= 18109 && khz < 18168) return 'USB';
    // 15m
    if (khz >= 21000 && khz < 21070) return 'CW-U';
    if (khz >= 21070 && khz < 21149) return 'DATA-U'; // FT8 21074, FT4 21140
    if (khz >= 21149 && khz < 21450) return 'USB';
    // 12m
    if (khz >= 24890 && khz < 24915) return 'CW-U';
    if (khz >= 24915 && khz < 24929) return 'DATA-U'; // FT8 24915, FT4 24919
    if (khz >= 24929 && khz < 24990) return 'USB';
    // 10m
    if (khz >= 28000 && khz < 28070) return 'CW-U';
    if (khz >= 28070 && khz < 28190) return 'DATA-U'; // FT8 28074, FT4 28180
    if (khz >= 28190 && khz < 28225) return 'USB';
    if (khz >= 28225 && khz < 29000) return 'USB';
    if (khz >= 29000 && khz < 29700) return 'FM';
    // 6m
    if (khz >= 50000 && khz < 50100) return 'CW-U';
    if (khz >= 50100 && khz < 50500) return 'USB';
    if (khz >= 50500 && khz < 54000) return 'FM';
    // 4m
    if (khz >= 70000 && khz < 70500) return 'USB';
    // 2m
    if (khz >= 144000 && khz < 144500) return 'USB';
    if (khz >= 144500 && khz < 148000) return 'FM';

    return null;
}

// Settings > Band Plan > "change mode automatically when tuning", rendered by
// each app's Razor pages as window.ywcAutoModeChangeOnTune or
// window.iwcAutoModeChangeOnTune. Compared against false, so a page that does
// not render it keeps the old behaviour (on).
function autoModeChangeOff() {
    return globalThis.ywcAutoModeChangeOnTune === false
        || globalThis.iwcAutoModeChangeOnTune === false;
}

/**
 * modeForHz, but obeying the operator's "change mode automatically when
 * tuning from the band plan" setting (Settings > Band Plan). Returns null
 * when that setting is off, which every caller already treats as "leave the
 * mode alone" because modeForHz returns null out of band too.
 *
 * Use this, not modeForHz, for any mode change the operator did not ask for
 * by name: clicking the spectrum, clicking a DX spot, stepping through spots
 * from the keyboard. Picking a named segment from a VFO band dropdown is an
 * explicit choice and keeps using the segment's own mode.
 *
 * Why it matters more than a wrong label: SSB MOD SOURCE defaults to MIC and
 * DATA MOD SOURCE to REAR on the FTdx101MP/D and FTdx10, so a mode change
 * nobody asked for moves the transmit audio input from the rear/USB port to
 * the front-panel microphone. Receive goes on decoding, so it stays invisible
 * until the operator transmits. Discussion #169 (Bruce VK2RT, RTTY contest).
 *
 * Safe to import from any copy of this module despite the note above about
 * bandPlanCopies: like modeForHz it reads no table, only the flag, and it
 * reads it at call time so a late Razor assignment still wins.
 */
export function autoModeForHz(hz) {
    // Undefined on pages that never render the flag (and in unit tests), so
    // default to on — the behaviour everyone had before this setting existed.
    // Each app renders its own name; only one is ever present on a page.
    if (autoModeChangeOff()) return null;

    // A panel whose whole job is to sit in one mode while the operator tunes
    // around registers itself in globalThis.radioModeHolds while it is open,
    // and the band plan stands down for as long as it is there.
    //
    // Without this, tuning round a signal with IWC's RTTY tuner open took the
    // radio out from under it: on 30m the plan says CW for 10.100, so the
    // click that moved the dial also wrote CW-U, the page's mode guard saw a
    // mode the tuner is no use in and closed the dialog two seconds later, and
    // the tuner's own restore then put the pre-tuner mode back. From the bench,
    // 2026-10-09: "when i change the frequency, the radio reverts to cw and
    // rtty tune stops". The mode is the panel's until the operator closes it.
    if (globalThis.radioModeHolds?.size) return null;
    return modeForHz(hz);
}

/**
 * The radio mode for a DX spot whose comment names its mode ("CW 22 dB",
 * "FT8 -12"), or null when the comment names none. A spot's own mode beats
 * the band plan: a US CW station at 7.110 or an SSB DXpedition in a CW
 * segment would otherwise be tuned in the wrong mode. SSB takes the usual
 * sideband: LSB below 10 MHz except the 60m channels, USB above.
 */
export function modeForSpotMode(hz, spotMode) {
    const m = String(spotMode || '').toUpperCase();
    if (!m) return null;
    const khz = hz / 1000;
    if (m === 'CW') return 'CW-U';
    if (m === 'SSB' || m === 'USB' || m === 'LSB') {
        if (m !== 'SSB') return m;
        return khz < 10000 && !(khz >= 5250 && khz < 5450) ? 'LSB' : 'USB';
    }
    if (m === 'RTTY') return 'RTTY-L';
    if (m === 'AM') return 'AM';
    if (m === 'FM') return 'FM';
    if (/^(FT8|FT4|JS8|JT65|JT9|JT4|MFSK|FSK441|MSK144|PSK\d*|DATA|DIGITAL)$/.test(m)) return 'DATA-U';
    return null;
}

/**
 * autoModeForHz for a DX spot click: the spot's own mode when its comment
 * names one, else the band plan. Null whenever autoModeForHz would be (the
 * setting is off, or a panel holds the mode).
 */
export function autoModeForSpot(hz, spotMode) {
    if (autoModeChangeOff()) return null;
    if (globalThis.radioModeHolds?.size) return null;
    return modeForSpotMode(hz, spotMode) ?? modeForHz(hz);
}
