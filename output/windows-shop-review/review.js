const art = '../../Assets/StickFighter/Content/Sprites/UI/';
const accessories = [
    { id: 'cap', name: 'Corner Cap', slot: 'Head', cost: 200, src: 'art/cap.svg', note: 'Sits above the brow and turns with the head.' },
    { id: 'vest', name: 'Ring Vest', slot: 'Torso', cost: 350, src: 'art/vest.svg', note: 'Follows the chest and leaves the shoulders clear.' },
    { id: 'glove', name: 'Boxing Gloves', slot: 'Hands', cost: 400, src: art + 'Accessories/acc-boxing-gloves.png', fit: 'art/glove.svg', note: 'A pair of gloves follows the left and right hands.' },
    { id: 'elbow', name: 'Corner Guards', slot: 'Elbows', cost: 250, src: 'art/elbow.svg', note: 'A separate pair of guards follows the elbow joints.' },
    { id: 'headband', name: 'Ninja Headband', slot: 'Head', cost: 300, src: art + 'Accessories/acc-ninja-headband.png', note: 'Wraps across the fighter’s forehead.' },
    { id: 'belt', name: 'Champion Belt', slot: 'Waist', cost: 500, src: art + 'Accessories/acc-champion-belt.png', note: 'Sits at the waist below the torso.' }
];
const skins = [
    ['navy', 'Classic Navy', 'Default palette', 0, 'classic-navy'],
    ['cyan', 'Neon Cyan', 'Special palette', 500, 'neon-cyan'],
    ['crimson', 'Crimson Fury', 'Warrior palette', 500, 'crimson-fury'],
    ['ninja', 'Shadow Ninja', 'Stealth palette', 750, 'shadow-ninja'],
    ['gold', 'Golden Master', 'Champion skin', 1000, 'golden-master']
].map(([id, name, slot, cost, asset]) => ({ id, name, slot, cost, src: art + 'Skins/skin-' + asset + '.png', note: 'A colorway for your fighter.' }));
const packs = [
    ['uppercut', 'Dragon Uppercut', 450, 'dragon-uppercut'],
    ['tornado', 'Tornado Kick', 600, 'tornado-kick'],
    ['ironwall', 'Iron Wall Guard', 400, 'iron-wall']
].map(([id, name, cost, asset]) => ({ id, name, cost, slot: 'Move template', src: art + 'Moves/move-' + asset + '.png', note: 'Adds a move template to your library.' }));
const catalog = { skin: skins, accessory: accessories, move: packs };
const items = [...skins, ...accessories, ...packs];
const matches = [
    ['Win', 'Match 021', '01:12', '3', '4', '+100'],
    ['Loss', 'Match 020', '00:54', '2', '1', '+20'],
    ['Draw', 'Match 019', '01:36', '4', '2', '+50']
];
const feats = [
    { name: 'First Blood', caption: 'Win a match against the computer.', value: 1, max: 1, reward: 100 },
    { name: 'Iron Wall', caption: 'Block 20 incoming attacks.', value: 12, max: 20, reward: 150 },
    { name: 'Combo Master', caption: 'Land a three-hit combo.', value: 3, max: 3, reward: 200, claimed: true }
];
const $ = id => document.getElementById(id);
const dialog = $('dialog');
const owned = new Set(['navy', 'cap', 'glove']);
const equipped = new Set(['cap', 'glove']);
let equippedSkin = skins[0];
let category = 'skin';
let shopSelection = skins[1];
let lockerSelection = accessories[1];
let selection = shopSelection;
let screen = 'shop';
let record = 'history';
let coins = 900;
let mirror = false;
let fullFit = false;
let scenario = 'normal';
let onConfirm;
let opener;
let toastTimer;
const nav = {
    shop: ['STICK SHOP', 'Try gear on your fighter before you spend coins.'],
    locker: ['Fighter locker', 'Equip a piece in each slot to see how the full outfit fits.'],
    records: ['Fight records', 'Review match results and collect earned rewards.']
};

function notify(message, cue) {
    clearTimeout(toastTimer);
    $('status').textContent = message;
    toastTimer = setTimeout(() => $('status').textContent = '', 5500);
    if (cue) {
        const sound = new Audio('../../Assets/StickFighter/Audio/Resources/StickFighterAudio/' + cue + '.wav');
        sound.volume = 0.28;
        sound.play().catch(() => {});
    }
}

function openDialog(title, copy, confirmLabel, action, options = '') {
    opener = document.activeElement;
    $('dialog-title').textContent = title;
    $('dialog-copy').textContent = copy;
    $('dialog-options').innerHTML = options;
    $('confirm').textContent = confirmLabel || '';
    $('confirm').hidden = !confirmLabel;
    onConfirm = action;
    dialog.returnValue = 'cancel';
    dialog.showModal();
}

dialog.addEventListener('close', () => {
    const value = dialog.returnValue;
    const action = onConfirm;
    const source = opener;
    if (source?.isConnected) source.focus();
    if (value === 'confirm') action?.();
    if (value.startsWith('state:')) setScenario(value.slice(6));
});

function fitting(shop) {
    const shown = fullFit ? new Set(accessories.slice(0, 4).map(item => item.id)) : new Set(equipped);
    const pack = shop && category === 'move';
    if (shop && category === 'accessory') {
        accessories.filter(item => item.slot === selection.slot).forEach(item => shown.delete(item.id));
        shown.add(selection.id);
    }
    const sprites = accessories.filter(item => shown.has(item.id)).map(item =>
        '<img alt="" class="kit ' + item.id + '" src="' + (item.fit || item.src) + '">' +
        (item.id === 'glove' || item.id === 'elbow' ? '<img alt="" class="kit ' + item.id + ' other" src="' + (item.fit || item.src) + '">' : '')
    ).join('');
    const id = selection.id;
    const isOwned = owned.has(id);
    const skin = shop && category === 'skin';
    const fighter = skin ? selection : equippedSkin;
    const isEquipped = equipped.has(id) || equippedSkin.id === id;
    const action = shop && !isOwned ? (coins < selection.cost ? 'Not enough coins' : 'Buy · ' + selection.cost.toLocaleString('en-US') + ' coins') :
        pack ? 'Owned' : isEquipped ? (skin ? 'Equipped' : 'Unequip') : 'Equip';
    const unavailable = (shop && !isOwned && coins < selection.cost) || (!shop && !isOwned) || (pack && isOwned) || (skin && isEquipped);
    return (shop ? '<span class="booth-label">FITTING BOOTH</span>' : '') +
        '<div class="stage"><span class="stage-caption">' + (pack ? 'Move pack' : fullFit ? 'Full kit preview' : shop ? 'Try-on preview' : 'Equipped gear') + '</span>' +
        '<div class="fit-art' + (mirror ? ' mirror' : '') + '" role="img" aria-label="Fighter facing ' + (mirror ? 'left' : 'right') + ' with ' +
        (accessories.filter(item => shown.has(item.id)).map(item => item.name).join(', ') || 'no equipment') + '">' +
        (pack ? '<img class="pack-art" src="' + selection.src + '" alt="">' : '<img class="fighter" src="' + fighter.src + '" alt="">' + sprites) + '</div></div>' +
        '<div class="fitting"><h2>' + selection.name + '</h2>' + (shop ? '<span class="shop-tag">' + selection.slot.toUpperCase() + '</span>' : '') +
        '<p>' + (!shop && !isOwned ? 'Buy this item in the Shop to equip it.' : selection.note) + '</p>' +
        '<div class="fit-actions">' + (pack ? '' : '<button data-action="flip">Face ' + (mirror ? 'right' : 'left') + '</button><button data-action="try-all" aria-pressed="' + fullFit + '">' +
        (fullFit ? 'Show current' : 'Try full kit') + '</button>') + '<button data-action="gear" class="primary"' + (unavailable ? ' disabled' : '') + '>' + action + '</button></div></div>';
}

function renderGear() {
    const shop = screen === 'shop';
    if (shop) document.querySelectorAll('[data-category]').forEach(button => button.setAttribute('aria-pressed', button.dataset.category === category));
    $(shop ? 'items' : 'slots').innerHTML = (shop ? catalog[category] : accessories).map(item => {
        const isEquipped = equipped.has(item.id) || equippedSkin.id === item.id;
        const state = isEquipped ? 'Equipped' : owned.has(item.id) ? 'Owned' : shop ? item.cost.toLocaleString('en-US') + ' coins' : 'Empty';
        if (shop) {
            return '<button class="shop-card" data-item="' + item.id + '" aria-pressed="' + (item.id === selection.id) + '"><img src="' + item.src + '" alt=""><span><strong>' +
                item.name + '</strong><small>' + item.slot + '</small><b class="' + (isEquipped ? 'equipped' : '') + '">' + state + '</b></span></button>';
        }
        return '<button class="item" data-item="' + item.id + '" aria-pressed="' + (item.id === selection.id) + '"><img src="' + item.src + '" alt="">' +
            '<span><strong>' + item.slot + '</strong><small>' + item.name + '</small></span><span>' + state + '</span></button>';
    }).join('');
    $(shop ? 'shop-fit' : 'locker-fit').innerHTML = fitting(shop);
}

function renderRecords() {
    $('result-save').hidden = scenario !== 'pending';
    document.querySelectorAll('[data-record]').forEach(button => button.setAttribute('aria-pressed', button.dataset.record === record));
    if (record === 'history') {
        $('records-content').innerHTML = scenario === 'empty' ? '<p class="empty">No matches yet. Finish a Vs Computer match to start your history.</p>' :
            matches.map(([result, label, time, combo, blocks, reward]) =>
                '<article class="match"><span class="result ' + result.toLowerCase() + '">' + result + '</span><strong>' + label + '<small>' + time + '</small></strong>' +
                '<span>' + combo + '<small>Best combo</small></span><span>' + blocks + '<small>Guard blocks</small></span><span>' + reward + '<small>Coins</small></span></article>'
            ).join('');
        return;
    }
    $('records-content').innerHTML = feats.map((feat, i) =>
        '<div class="feat"><img src="' + art + 'Achievements/icon-trophy.png" alt=""><div><strong>' + feat.name + '</strong><small>' + feat.caption +
        '</small></div><div><progress aria-label="' + feat.name + ' progress" value="' + feat.value + '" max="' + feat.max + '"></progress><small>' +
        feat.value + ' / ' + feat.max + '</small></div><button data-claim="' + i + '" class="primary"' +
        (feat.claimed || feat.value < feat.max ? ' disabled' : '') + '>' + (feat.claimed ? 'Claimed' : feat.value < feat.max ? 'In progress' : 'Claim ' + feat.reward) + '</button></div>'
    ).join('');
}

function render() {
    $('coins').textContent = coins.toLocaleString('en-US');
    if (screen === 'records') renderRecords();
    else renderGear();
}

function show(next, focus = true) {
    screen = next;
    if (next === 'shop') selection = shopSelection;
    if (next === 'locker') selection = lockerSelection;
    $('title').textContent = nav[next][0];
    $('subtitle').textContent = nav[next][1];
    document.querySelectorAll('[data-screen]').forEach(button => {
        if (button.dataset.screen === next) button.setAttribute('aria-current', 'page');
        else button.removeAttribute('aria-current');
    });
    Object.keys(nav).forEach(page => $(page).hidden = page !== next);
    render();
    if (focus) $('title').focus();
}

function canSave() {
    if (scenario !== 'failed') return true;
    notify('Couldn’t save. Your coins and gear stayed the same. Try again.', 'error');
    return false;
}

function gearAction() {
    const item = selection;
    const { id, name, cost } = item;
    const skin = skins.includes(item);
    const pack = packs.includes(item);
    function equip() {
        if (skin) equippedSkin = item;
        else if (!pack) {
            accessories.filter(other => other.slot === item.slot).forEach(other => equipped.delete(other.id));
            equipped.add(id);
        }
    }
    if (owned.has(id)) {
        if (!canSave()) return;
        if (equipped.delete(id)) notify(name + ' unequipped.', 'equip');
        else { equip(); notify(name + ' equipped.', 'equip'); }
        fullFit = false;
        render();
        focusAction('gear');
    } else if (screen === 'shop' && coins >= cost) {
        openDialog('Buy ' + name + '?', 'Price: ' + cost + ' coins. Balance after purchase: ' + (coins - cost) + ' coins.', 'Buy gear', () => {
            if (!canSave()) return;
            coins -= cost;
            owned.add(id);
            equip();
            fullFit = false;
            render();
            focusAction('gear');
            notify(name + (pack ? ' added to your move library.' : ' purchased and equipped.'), 'confirm');
        });
    }
}

function setScenario(value) {
    scenario = value;
    if (value === 'normal' || value === 'low') coins = value === 'low' ? 25 : 900;
    if (value === 'failed') coins = 900;
    if (value === 'empty' || value === 'pending') { record = 'history'; show('records'); }
    if (value === 'backup') notify('A previous save was restored. Review your balance and equipment.');
    render();
}

function focusAction(action) {
    const active = $(screen);
    (active.querySelector('[data-action="' + action + '"]:not(:disabled)') || active.querySelector('[aria-pressed="true"]'))?.focus();
}

document.addEventListener('click', event => {
    const button = event.target.closest('button');
    if (!button) return;
    const { screen: next, item, action, record: view, claim, category: filter } = button.dataset;
    if (next) show(next);
    if (filter) {
        category = filter;
        shopSelection = selection = catalog[category][category === 'skin' ? 1 : 0];
        render();
    }
    if (item) {
        selection = items.find(entry => entry.id === item);
        if (screen === 'shop') shopSelection = selection;
        else lockerSelection = selection;
        render();
        $(screen).querySelector('[data-item="' + item + '"]').focus();
    }
    if (action === 'flip' || action === 'try-all') {
        if (action === 'flip') mirror = !mirror;
        else fullFit = !fullFit;
        render();
        focusAction(action);
    }
    if (action === 'gear') gearAction();
    if (view) { record = view; render(); }
    if (claim !== undefined) {
        const feat = feats[Number(claim)];
        if (feat.claimed || feat.value < feat.max || !canSave()) return;
        feat.claimed = true;
        coins += feat.reward;
        render();
        $('records').querySelector('[data-record="achievements"]').focus();
        notify(feat.name + ' claimed. +' + feat.reward + ' coins.', 'confirm');
    }
    if (button.id === 'retry' && scenario === 'pending') {
        if (matches[0][1] !== 'Match 022') {
            matches.unshift(['Win', 'Match 022', '01:08', '3', '2', '+100']);
            coins += 100;
        }
        setScenario('saved');
        $('title').focus();
        notify('Match saved. +100 coins.', 'save');
    }
    if (button.id === 'simulate') {
        openDialog('Review states', 'Choose a sample state to inspect in the interface.', null, null,
            ['normal:Sample balance', 'low:Insufficient coins', 'failed:Save failure', 'backup:Recovered save', 'empty:Empty history', 'pending:Pending match save'].map(entry => {
                const [id, title] = entry.split(':');
                return '<button value="state:' + id + '">' + title + '</button>';
            }).join(''));
    }
});

const initial = new URLSearchParams(location.search).get('screen');
show(Object.hasOwn(nav, initial) ? initial : 'shop', false);
