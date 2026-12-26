// Haritayı kaydırma, yakınlaştırma ve tıklanan yeri bulma. Ekrandaki öteki her şey C# ile yazılmıştır.
const NS = 'http://www.w3.org/2000/svg';
const KATMANLAR = ['e', 'd', 'c', 'b', 'a'];                 // servis yolundan ana yola

export function kur(svg, dotnet) {
    let b = svg.viewBox.baseVal, ilk = [b.x, b.y, b.width, b.height], tut = null, suruklendi = false;
    const parmaklar = new Map(), birak = new AbortController(), s = { signal: birak.signal };

    const olcek = () => svg.getScreenCTM()?.a || 1;           // bir metre kaç piksel
    const isaretler = () => svg.style.setProperty('--k', 1 / olcek());   // işaretler her yakınlıkta aynı boyda kalır
    const yer = (x, y) => new DOMPoint(x, y).matrixTransform(svg.getScreenCTM().inverse());
    function ayarla(x, y, en, boy) {
        const k = Math.min(Math.max(en, 500), 30000) / en;
        svg.setAttribute('viewBox', `${x + en * (1 - k) / 2} ${y + boy * (1 - k) / 2} ${en * k} ${boy * k}`);
        b = svg.viewBox.baseVal;
        isaretler();
    }
    function yakinlastir(k, m = { x: b.x + b.width / 2, y: b.y + b.height / 2 }) {
        if ((k < 1 && b.width <= 500) || (k > 1 && b.width >= 30000)) return;
        ayarla(m.x - (m.x - b.x) * k, m.y - (m.y - b.y) * k, b.width * k, b.height * k);
    }

    fetch('harita/yollar.json').then(r => r.json()).then(d => {
        const g = svg.querySelector('.yollar');
        for (const k of KATMANLAR) {
            const p = document.createElementNS(NS, 'path');
            p.setAttribute('class', 'yol-' + k);
            p.setAttribute('d', d[k]);
            g.append(p);
        }
    });

    svg.addEventListener('wheel', e => { e.preventDefault(); yakinlastir(e.deltaY < 0 ? 0.8 : 1.25, yer(e.clientX, e.clientY)); }, { passive: false, ...s });
    svg.addEventListener('pointerdown', e => { parmaklar.set(e.pointerId, e); suruklendi = parmaklar.size > 1; tut = e; }, s);
    addEventListener('pointermove', e => {
        if (!parmaklar.has(e.pointerId)) return;
        const once = [...parmaklar.values()];
        parmaklar.set(e.pointerId, e);
        const simdi = [...parmaklar.values()];
        if (simdi.length === 2) {                              // iki parmakla yakınlaştırma
            const ara = p => Math.hypot(p[0].clientX - p[1].clientX, p[0].clientY - p[1].clientY);
            yakinlastir(ara(once) / ara(simdi), yer((simdi[0].clientX + simdi[1].clientX) / 2, (simdi[0].clientY + simdi[1].clientY) / 2));
            return;
        }
        if (!suruklendi && Math.hypot(e.clientX - tut.clientX, e.clientY - tut.clientY) < 5) return;
        suruklendi = true;
        const k = olcek(), o = once[0];
        ayarla(b.x - (e.clientX - o.clientX) / k, b.y - (e.clientY - o.clientY) / k, b.width, b.height);
    }, s);
    for (const ad of ['pointerup', 'pointercancel']) addEventListener(ad, e => parmaklar.delete(e.pointerId), s);
    svg.addEventListener('click', e => {
        if (suruklendi) { e.stopPropagation(); suruklendi = false; return; }   // sürükleme bitişi tıklama sayılmaz
        const p = yer(e.clientX, e.clientY);
        dotnet.invokeMethodAsync('Tiklandi', p.x, p.y);
    }, { capture: true, ...s });

    const boyut = new ResizeObserver(isaretler);
    boyut.observe(svg);
    return {
        yakinlastir: k => yakinlastir(k),
        basa: () => ayarla(...ilk),
        goster(x, y) {                                         // seçilen olay görünmüyorsa haritayı ona kaydır
            const r = svg.getBoundingClientRect(), a = yer(r.left, r.top), z = yer(r.right, r.bottom), m = 1 / olcek();   // üstte düğmeler, altta künye var
            if (x < a.x + 30 * m || x > z.x - 30 * m || y < a.y + 80 * m || y > z.y - 60 * m) ayarla(x - b.width / 2, y - b.height / 2, b.width, b.height);
        },
        birak() { birak.abort(); boyut.disconnect(); },
    };
}
