/**
 * Arena Kurs 2027 YKS & LGS Score & Ranking Calculator Engine
 * Consumes centralized parameters injected by ScoreCalculationService.
 */
(function () {
    'use strict';

    const cfg = window.ARENA_SCORE_CONFIG || null;
    if (!cfg) return;

    const subjectMap = {};
    (cfg.subjects || []).forEach(s => { subjectMap[s.Key] = s; });

    let currentMode = 'Say';

    const modeMeta = {
        Tyt: {
            label: 'TYT (Temel Yeterlilik Testi)',
            showTyt: true, showAytMat: false, showAytFen: false, showAytEdSos1: false, showAytSos2: false, showYdt: false, showLgs: false, showObp: true,
            penalty: 4
        },
        Say: {
            label: 'AYT Sayısal (SAY)',
            showTyt: true, showAytMat: true, showAytFen: true, showAytEdSos1: false, showAytSos2: false, showYdt: false, showLgs: false, showObp: true,
            penalty: 4
        },
        Ea: {
            label: 'AYT Eşit Ağırlık (EA)',
            showTyt: true, showAytMat: true, showAytFen: false, showAytEdSos1: true, showAytSos2: false, showYdt: false, showLgs: false, showObp: true,
            penalty: 4
        },
        Soz: {
            label: 'AYT Sözel (SÖZ)',
            showTyt: true, showAytMat: false, showAytFen: false, showAytEdSos1: true, showAytSos2: true, showYdt: false, showLgs: false, showObp: true,
            penalty: 4
        },
        Ydt: {
            label: 'YDT (Yabancı Dil)',
            showTyt: true, showAytMat: false, showAytFen: false, showAytEdSos1: false, showAytSos2: false, showYdt: true, showLgs: false, showObp: true,
            penalty: 4
        },
        Lgs: {
            label: 'LGS (8. Sınıf Merkezi Sınav)',
            showTyt: false, showAytMat: false, showAytFen: false, showAytEdSos1: false, showAytSos2: false, showYdt: false, showLgs: true, showObp: false,
            penalty: 3
        }
    };

    function getEl(id) { return document.getElementById(id); }

    function setSectionVisibility(id, visible) {
        const el = getEl(id);
        if (!el) return;
        el.style.display = visible ? 'block' : 'none';
    }

    function switchMode(mode) {
        if (!modeMeta[mode]) return;
        currentMode = mode;
        const meta = modeMeta[mode];

        document.querySelectorAll('.calc-mode-btn').forEach(btn => {
            const m = btn.getAttribute('data-mode');
            const active = m === mode;
            btn.classList.toggle('active', active);
            btn.setAttribute('aria-pressed', active ? 'true' : 'false');
        });

        setSectionVisibility('obpPanel', meta.showObp);
        setSectionVisibility('secTyt', meta.showTyt);
        setSectionVisibility('secAytMat', meta.showAytMat);
        setSectionVisibility('secAytFen', meta.showAytFen);
        setSectionVisibility('secAytEdSos1', meta.showAytEdSos1);
        setSectionVisibility('secAytSos2', meta.showAytSos2);
        setSectionVisibility('secYdt', meta.showYdt);
        setSectionVisibility('secLgs', meta.showLgs);

        const anyAyt = meta.showAytMat || meta.showAytFen || meta.showAytEdSos1 || meta.showAytSos2 || meta.showYdt;
        setSectionVisibility('secSecondSessionWrapper', anyAyt);

        const activeModeEl = getEl('summaryModeLabel');
        if (activeModeEl) activeModeEl.textContent = meta.label;

        const refNoteEl = getEl('summaryRefNote');
        if (refNoteEl) refNoteEl.textContent = mode === 'Lgs' ? cfg.lgsReferenceNote : cfg.yksReferenceNote;

        const obpSummaryRow = getEl('summaryObpRow');
        if (obpSummaryRow) obpSummaryRow.style.display = meta.showObp ? 'flex' : 'none';

        const placementLabelEl = getEl('summaryPlacementLabel');
        if (placementLabelEl) placementLabelEl.textContent = meta.showObp ? 'Tahmini Yerleştirme Puanı (OBP Dahil)' : 'Tahmini LGS Puanı (500 Üzerinden)';

        const rankTitleEl = getEl('summaryRankTitle');
        if (rankTitleEl) rankTitleEl.textContent = mode === 'Lgs' ? 'Tahmini Yüzdelik Dilim' : 'Tahmini Başarı Sıralaması';

        recalculateAll();
    }

    function parseSanitizedCount(inputEl, maxQ) {
        if (!inputEl) return { value: 0, adjusted: false };
        const raw = (inputEl.value || '').trim();
        if (raw === '') return { value: 0, adjusted: false };

        let adjusted = false;
        const normalizedRaw = raw.replace(',', '.');
        const numericVal = Number(normalizedRaw);

        let n;
        if (!Number.isFinite(numericVal) || /[.,]/.test(raw) || numericVal % 1 !== 0) {
            n = Number.isFinite(numericVal) ? Math.floor(numericVal) : 0;
            adjusted = true;
        } else {
            n = numericVal;
        }

        if (n < 0) { n = 0; adjusted = true; }
        if (n > maxQ) { n = maxQ; adjusted = true; }

        if (adjusted) {
            inputEl.value = String(n);
        }

        return { value: n, adjusted: adjusted };
    }

    function readSubject(key, penaltyDivisor) {
        const def = subjectMap[key];
        const maxQ = def ? def.MaxQuestions : 40;
        const dEl = document.querySelector(`.sc-correct[data-subject="${key}"]`);
        const yEl = document.querySelector(`.sc-wrong[data-subject="${key}"]`);
        const blankEl = getEl(`blank_${key}`);
        const netEl = getEl(`net_${key}`);

        const dParsed = parseSanitizedCount(dEl, maxQ);
        const yParsed = parseSanitizedCount(yEl, maxQ);

        let d = dParsed.value;
        let y = yParsed.value;
        let adjusted = dParsed.adjusted || yParsed.adjusted;

        if (d + y > maxQ) {
            y = Math.max(0, maxQ - d);
            if (yEl) yEl.value = String(y);
            adjusted = true;
        }

        const blank = Math.max(0, maxQ - d - y);
        const netRaw = d - (y / penaltyDivisor);
        const net = Number.isFinite(netRaw) ? netRaw : 0;

        if (blankEl) blankEl.textContent = String(blank);
        if (netEl) netEl.textContent = net.toFixed(2);

        return { correct: d, wrong: y, blank: blank, net: net, adjusted: adjusted };
    }

    function estimateYksRank(mode, placementScore) {
        const curve = (cfg.yksRankCurves || {})[mode];
        if (!curve || curve.length === 0) return 'Referans sıralama verisi bulunamadı.';
        const minScore = curve[curve.length - 1].Score;
        if (placementScore < minScore) {
            return `2025 ÖSYM referans aralığının (${minScore} puan) altında kaldığı için tahmini sıralama üretilemedi.`;
        }
        if (placementScore >= curve[0].Score) {
            return `İlk ${curve[0].Rank.toLocaleString('tr-TR')} – 150 (2025 ÖSYM Referansı)`;
        }
        for (let i = 0; i < curve.length - 1; i++) {
            const upper = curve[i];
            const lower = curve[i + 1];
            if (placementScore <= upper.Score && placementScore >= lower.Score) {
                const ratio = (upper.Score - placementScore) / (upper.Score - lower.Score);
                const estRank = Math.round(upper.Rank + ratio * (lower.Rank - upper.Rank));
                const lowBand = Math.max(1, Math.round(estRank * 0.88));
                const highBand = Math.max(lowBand + 50, Math.round(estRank * 1.12));
                return `~ ${estRank.toLocaleString('tr-TR')} (${lowBand.toLocaleString('tr-TR')} – ${highBand.toLocaleString('tr-TR')} bandı)`;
            }
        }
        return 'Referans aralığı dışında.';
    }

    function estimateLgsPercentile(score) {
        const curve = cfg.lgsPercentileCurve || [];
        if (curve.length === 0) return 'Referans yüzdelik dilim verisi bulunamadı.';
        if (score < 200) {
            return '2025 MEB referans aralığının (200 puan) altında kaldığı için yüzdelik dilim tahmin edilemedi.';
        }
        if (score >= 499) {
            return '%0,01 – %0,05 (2025 MEB Referansı)';
        }
        for (let i = 0; i < curve.length - 1; i++) {
            const upper = curve[i];
            const lower = curve[i + 1];
            if (score <= upper.Score && score >= lower.Score) {
                const ratio = (upper.Score - score) / (upper.Score - lower.Score);
                const estPct = upper.Percentile + ratio * (lower.Percentile - upper.Percentile);
                const lowPct = Math.max(0.01, estPct * 0.85);
                const highPct = Math.min(99.9, estPct * 1.15);
                return `~ %${estPct.toFixed(2).replace('.', ',')} (%${lowPct.toFixed(2).replace('.', ',')} – %${highPct.toFixed(2).replace('.', ',')} bandı)`;
            }
        }
        return 'Referans dilim aralığı dışında.';
    }

    function recalculateAll() {
        const meta = modeMeta[currentMode];
        let anyAdjusted = false;

        // Read relevant subjects
        const s = {};
        if (currentMode === 'Lgs') {
            ['lgsTurkce', 'lgsMat', 'lgsFen', 'lgsInkilap', 'lgsDin', 'lgsIngilizce'].forEach(k => {
                s[k] = readSubject(k, 3);
                if (s[k].adjusted) anyAdjusted = true;
            });
        } else {
            ['tytTurkce', 'tytSosyal', 'tytMat', 'tytFen',
             'aytMat', 'aytFizik', 'aytKimya', 'aytBiyo',
             'aytEdebiyat', 'aytTarih1', 'aytCografya1',
             'aytTarih2', 'aytCografya2', 'aytFelsefe', 'aytDin',
             'ydt'].forEach(k => {
                s[k] = readSubject(k, 4);
                if (s[k].adjusted) anyAdjusted = true;
            });
        }

        const warnBanner = getEl('inputClampWarning');
        if (warnBanner) warnBanner.style.display = anyAdjusted ? 'block' : 'none';

        const ruleAlert = getEl('summaryRuleAlert');
        const rawScoreEl = getEl('summaryRawScore');
        const placementScoreEl = getEl('summaryPlacementScore');
        const rankTextEl = getEl('summaryRankText');
        const totalNet1Label = getEl('summaryNet1Label');
        const totalNet1Val = getEl('summaryNet1Val');
        const totalNet2Row = getEl('summaryNet2Row');
        const totalNet2Label = getEl('summaryNet2Label');
        const totalNet2Val = getEl('summaryNet2Val');

        if (currentMode === 'Lgs') {
            const totalLgsNet = s.lgsTurkce.net + s.lgsMat.net + s.lgsFen.net + s.lgsInkilap.net + s.lgsDin.net + s.lgsIngilizce.net;
            const totalLgsDisplay = getEl('totalLgsNet');
            if (totalLgsDisplay) totalLgsDisplay.textContent = totalLgsNet.toFixed(2);

            if (totalNet1Label) totalNet1Label.textContent = 'Toplam LGS Neti (90 Soru)';
            if (totalNet1Val) totalNet1Val.textContent = totalLgsNet.toFixed(2);
            if (totalNet2Row) totalNet2Row.style.display = 'none';

            const anyAttempted = Object.values(s).some(x => x.correct > 0 || x.wrong > 0);
            if (!anyAttempted) {
                if (ruleAlert) {
                    ruleAlert.textContent = 'Puan hesaplaması için en az bir dersten doğru veya yanlış sayısı giriniz.';
                    ruleAlert.style.display = 'block';
                }
                if (rawScoreEl) rawScoreEl.textContent = '--';
                if (placementScoreEl) placementScoreEl.textContent = '--';
                if (rankTextEl) rankTextEl.textContent = 'Giriş bekleniyor';
                return;
            }

            if (ruleAlert) ruleAlert.style.display = 'none';
            const lw = cfg.lgsWeights;
            let lgsScore = cfg.lgsBaseScore
                + (s.lgsTurkce.net * lw.lgsTurkce)
                + (s.lgsMat.net * lw.lgsMat)
                + (s.lgsFen.net * lw.lgsFen)
                + (s.lgsInkilap.net * lw.lgsInkilap)
                + (s.lgsDin.net * lw.lgsDin)
                + (s.lgsIngilizce.net * lw.lgsIngilizce);
            lgsScore = Math.min(500, Math.max(100, lgsScore));

            if (rawScoreEl) rawScoreEl.textContent = lgsScore.toFixed(2);
            if (placementScoreEl) placementScoreEl.textContent = lgsScore.toFixed(2);
            if (rankTextEl) rankTextEl.textContent = estimateLgsPercentile(lgsScore);
            return;
        }

        // YKS Modes
        const diplomaEl = getEl('diplomaGrade');
        const diplomaRawStr = (diplomaEl ? diplomaEl.value : '85').trim().replace(',', '.');
        let diploma = diplomaRawStr === '' ? 50 : parseFloat(diplomaRawStr);
        if (!Number.isFinite(diploma)) { diploma = 50; anyAdjusted = true; }
        if (diploma < 50 && diplomaRawStr !== '') { diploma = 50; }
        if (diploma > 100) { diploma = 100; if (diplomaEl) diplomaEl.value = '100'; anyAdjusted = true; }

        if (warnBanner) warnBanner.style.display = anyAdjusted ? 'block' : 'none';

        const isBroken = !!(getEl('obpCheck') && getEl('obpCheck').checked);
        const obpVal = diploma * 5.0;
        const obpContrib = obpVal * (isBroken ? 0.06 : 0.12);

        const obpPointsEl = getEl('obpPoints');
        if (obpPointsEl) obpPointsEl.textContent = obpContrib.toFixed(2);
        const summaryObpValEl = getEl('summaryObpVal');
        if (summaryObpValEl) summaryObpValEl.textContent = `+${obpContrib.toFixed(2)} (${obpVal.toFixed(0)} OBP)`;

        const tytNet = s.tytTurkce.net + s.tytSosyal.net + s.tytMat.net + s.tytFen.net;
        const totalTytEl = getEl('totalTytNet');
        if (totalTytEl) totalTytEl.textContent = tytNet.toFixed(2);

        if (totalNet1Label) totalNet1Label.textContent = 'Toplam TYT Neti (120 Soru)';
        if (totalNet1Val) totalNet1Val.textContent = tytNet.toFixed(2);

        const tytRuleMet = s.tytTurkce.net >= 0.5 || s.tytMat.net >= 0.5;
        let secondSessionRuleMet = true;
        let secondSessionLabel = '';
        let secondSessionNet = 0;
        let ruleErrMsg = '';

        if (!tytRuleMet) {
            ruleErrMsg = 'ÖSYM kuralı gereği TYT puanı için Türkçe veya Temel Matematik testlerinden en az birinde 0,5 net gereklidir.';
        }

        let rawScore = 100;
        const tw = cfg.tytWeights;
        const tiw = cfg.tytInAytWeights;
        const tytContribInAyt = 100
            + (s.tytTurkce.net * tiw.tytTurkce)
            + (s.tytSosyal.net * tiw.tytSosyal)
            + (s.tytMat.net * tiw.tytMat)
            + (s.tytFen.net * tiw.tytFen);

        if (currentMode === 'Tyt') {
            if (totalNet2Row) totalNet2Row.style.display = 'none';
            rawScore = 100
                + (s.tytTurkce.net * tw.tytTurkce)
                + (s.tytSosyal.net * tw.tytSosyal)
                + (s.tytMat.net * tw.tytMat)
                + (s.tytFen.net * tw.tytFen);
        } else if (currentMode === 'Say') {
            const fenNet = s.aytFizik.net + s.aytKimya.net + s.aytBiyo.net;
            secondSessionNet = s.aytMat.net + fenNet;
            secondSessionLabel = 'AYT Sayısal Neti (80 Soru)';
            secondSessionRuleMet = s.aytMat.net >= 0.5 || fenNet >= 0.5;
            if (tytRuleMet && !secondSessionRuleMet) {
                ruleErrMsg = 'SAY puanı için AYT Matematik veya AYT Fen Bilimleri testlerinin en az birinden 0,5 net gereklidir.';
            }
            const sw = cfg.sayWeights;
            rawScore = tytContribInAyt
                + (s.aytMat.net * sw.aytMat)
                + (s.aytFizik.net * sw.aytFizik)
                + (s.aytKimya.net * sw.aytKimya)
                + (s.aytBiyo.net * sw.aytBiyo);
        } else if (currentMode === 'Ea') {
            const edSos1 = s.aytEdebiyat.net + s.aytTarih1.net + s.aytCografya1.net;
            secondSessionNet = s.aytMat.net + edSos1;
            secondSessionLabel = 'AYT Eşit Ağırlık Neti (80 Soru)';
            secondSessionRuleMet = s.aytMat.net >= 0.5 || edSos1 >= 0.5;
            if (tytRuleMet && !secondSessionRuleMet) {
                ruleErrMsg = 'EA puanı için AYT Matematik veya Edebiyat-Sosyal-1 testlerinin en az birinden 0,5 net gereklidir.';
            }
            const ew = cfg.eaWeights;
            rawScore = tytContribInAyt
                + (s.aytMat.net * ew.aytMat)
                + (s.aytEdebiyat.net * ew.aytEdebiyat)
                + (s.aytTarih1.net * ew.aytTarih1)
                + (s.aytCografya1.net * ew.aytCografya1);
        } else if (currentMode === 'Soz') {
            const edSos1 = s.aytEdebiyat.net + s.aytTarih1.net + s.aytCografya1.net;
            const sos2 = s.aytTarih2.net + s.aytCografya2.net + s.aytFelsefe.net + s.aytDin.net;
            secondSessionNet = edSos1 + sos2;
            secondSessionLabel = 'AYT Sözel Neti (80 Soru)';
            secondSessionRuleMet = edSos1 >= 0.5 || sos2 >= 0.5;
            if (tytRuleMet && !secondSessionRuleMet) {
                ruleErrMsg = 'SÖZ puanı için Edebiyat-Sosyal-1 veya Sosyal Bilimler-2 testlerinin en az birinden 0,5 net gereklidir.';
            }
            const sz = cfg.sozWeights;
            rawScore = tytContribInAyt
                + (s.aytEdebiyat.net * sz.aytEdebiyat)
                + (s.aytTarih1.net * sz.aytTarih1)
                + (s.aytCografya1.net * sz.aytCografya1)
                + (s.aytTarih2.net * sz.aytTarih2)
                + (s.aytCografya2.net * sz.aytCografya2)
                + (s.aytFelsefe.net * sz.aytFelsefe)
                + (s.aytDin.net * sz.aytDin);
        } else if (currentMode === 'Ydt') {
            secondSessionNet = s.ydt.net;
            secondSessionLabel = 'YDT Yabancı Dil Neti (80 Soru)';
            secondSessionRuleMet = s.ydt.net >= 0.5;
            if (tytRuleMet && !secondSessionRuleMet) {
                ruleErrMsg = 'DİL puanı için YDT testinden en az 0,5 net gereklidir.';
            }
            rawScore = tytContribInAyt + (s.ydt.net * cfg.ydtWeight);
        }

        if (currentMode !== 'Tyt' && totalNet2Row) {
            totalNet2Row.style.display = 'flex';
            if (totalNet2Label) totalNet2Label.textContent = secondSessionLabel;
            if (totalNet2Val) totalNet2Val.textContent = secondSessionNet.toFixed(2);
        }

        if (!tytRuleMet || !secondSessionRuleMet) {
            if (ruleAlert) {
                ruleAlert.textContent = ruleErrMsg;
                ruleAlert.style.display = 'block';
            }
            if (rawScoreEl) rawScoreEl.textContent = '--';
            if (placementScoreEl) placementScoreEl.textContent = '--';
            if (rankTextEl) rankTextEl.textContent = '0,5 net koşulu sağlanmadı';
            return;
        }

        if (ruleAlert) ruleAlert.style.display = 'none';
        rawScore = Math.min(500, Math.max(100, rawScore));
        const placementScore = Math.min(560, Math.max(100, rawScore + obpContrib));

        if (rawScoreEl) rawScoreEl.textContent = rawScore.toFixed(2);
        if (placementScoreEl) placementScoreEl.textContent = placementScore.toFixed(2);
        if (rankTextEl) rankTextEl.textContent = estimateYksRank(currentMode, placementScore);
    }

    function resetInputs() {
        document.querySelectorAll('.sc-correct, .sc-wrong').forEach(el => {
            el.value = '0';
        });
        const diplomaEl = getEl('diplomaGrade');
        if (diplomaEl) diplomaEl.value = '85';
        const brokenEl = getEl('obpCheck');
        if (brokenEl) brokenEl.checked = false;

        recalculateAll();
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('.calc-mode-btn').forEach(btn => {
            btn.addEventListener('click', function () {
                switchMode(this.getAttribute('data-mode'));
            });
        });

        document.querySelectorAll('.sc-correct, .sc-wrong').forEach(input => {
            input.addEventListener('input', recalculateAll);
        });

        const diplomaEl = getEl('diplomaGrade');
        if (diplomaEl) {
            diplomaEl.addEventListener('input', recalculateAll);
            diplomaEl.addEventListener('blur', function () {
                let v = parseFloat(this.value);
                if (isNaN(v) || v < 50) this.value = '50';
                else if (v > 100) this.value = '100';
                recalculateAll();
            });
        }

        const brokenEl = getEl('obpCheck');
        if (brokenEl) brokenEl.addEventListener('change', recalculateAll);

        const resetBtn = getEl('btnResetCalculator');
        if (resetBtn) resetBtn.addEventListener('click', resetInputs);

        switchMode('Say');
    });
})();
