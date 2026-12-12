<?php
declare(strict_types=1);

session_start([
    'use_strict_mode' => true,
    'cookie_httponly' => true,
    'cookie_samesite' => 'Lax',
    'cookie_secure' => !empty($_SERVER['HTTPS']) && $_SERVER['HTTPS'] !== 'off',
]);
header('Cache-Control: no-store');

$words = [
    ['glyph' => '🍎', 'answer' => 'リンゴ', 'reading' => 'ringo', 'meaning' => 'quả táo', 'extra' => ['ラ', 'マ', 'ク']],
    ['glyph' => '🍌', 'answer' => 'バナナ', 'reading' => 'banana', 'meaning' => 'quả chuối', 'extra' => ['ゴ', 'イ', 'マ']],
    ['glyph' => '🍇', 'answer' => 'ぶどう', 'reading' => 'budō', 'meaning' => 'quả nho', 'extra' => ['み', 'な', 'す']],
    ['glyph' => '🍉', 'answer' => 'すいか', 'reading' => 'suika', 'meaning' => 'quả dưa hấu', 'extra' => ['う', 'こ', 'も']],
    ['glyph' => '🍓', 'answer' => 'いちご', 'reading' => 'ichigo', 'meaning' => 'quả dâu tây', 'extra' => ['ぶ', 'か', 'し']],
    ['glyph' => '🍑', 'answer' => 'もも', 'reading' => 'momo', 'meaning' => 'quả đào', 'extra' => ['み', 'こ', 'か']],
];

function h(string $value): string
{
    return htmlspecialchars($value, ENT_QUOTES, 'UTF-8');
}

function newRound(array &$game, array $words): void
{
    $word = $words[$game['order'][$game['position']]];
    $letters = preg_split('//u', $word['answer'], -1, PREG_SPLIT_NO_EMPTY);
    $game['length'] = count($letters);
    $game['tiles'] = array_merge($letters, $word['extra']);
    shuffle($game['tiles']);
    $game['selected'] = [];
    $game['feedback'] = '';
    $game['attempted'] = false;
}

$game = $_SESSION['game'] ?? ['phase' => 'home'];
$_SESSION['form_token'] ??= bin2hex(random_bytes(24));
$total = count($words);

if ($_SERVER['REQUEST_METHOD'] === 'POST') {
    $token = $_POST['token'] ?? null;
    $action = $_POST['action'] ?? null;

    if (is_string($token) && hash_equals($_SESSION['form_token'], $token)) {
        if ($action === 'start' && in_array($game['phase'], ['home', 'results'], true)) {
            $game = ['phase' => 'adventure', 'order' => array_keys($words), 'position' => 0, 'score' => 0];
            newRound($game, $words);
        } elseif (in_array($game['phase'], ['adventure', 'challenge'], true)) {
            if ($action === 'check' && $game['feedback'] !== 'correct') {
                $submitted = $_POST['selection'] ?? null;
                $selection = is_array($submitted) ? array_values($submitted) : [];
                $valid = count($selection) === $game['length'];
                $selected = [];
                $answer = '';

                foreach ($selection as $index) {
                    if (!is_string($index) || !preg_match('/^[0-9]$/D', $index)
                        || !isset($game['tiles'][(int) $index]) || in_array((int) $index, $selected, true)) {
                        $valid = false;
                        break;
                    }
                    $selected[] = (int) $index;
                    $answer .= $game['tiles'][(int) $index];
                }

                if ($valid) {
                    $game['selected'] = $selected;
                    $word = $words[$game['order'][$game['position']]];
                    $correct = $answer === $word['answer'];
                    if ($correct && $game['phase'] === 'challenge' && !$game['attempted']) {
                        $game['score']++;
                    }
                    $game['feedback'] = $correct ? 'correct' : 'incorrect';
                    $game['attempted'] = true;
                }
            } elseif ($action === 'next' && $game['feedback'] === 'correct') {
                $game['position']++;
                if ($game['position'] < $total) {
                    newRound($game, $words);
                } elseif ($game['phase'] === 'adventure') {
                    $game['phase'] = 'transition';
                } else {
                    $game['phase'] = 'results';
                }
            }
        } elseif ($action === 'challenge' && $game['phase'] === 'transition') {
            $game['phase'] = 'challenge';
            $game['position'] = 0;
            shuffle($game['order']);
            newRound($game, $words);
        }

        $_SESSION['game'] = $game;
        $_SESSION['form_token'] = bin2hex(random_bytes(24));
    }

    header('Location: ./', true, 303);
    exit;
}

$token = $_SESSION['form_token'];
$phase = $game['phase'];
$playing = in_array($phase, ['adventure', 'challenge'], true);
$challenge = $phase === 'challenge';
if ($playing) {
    $word = $words[$game['order'][$game['position']]];
    $correct = $game['feedback'] === 'correct';
    $wrong = $game['feedback'] === 'incorrect';
    $progress = $game['position'] + 1;
}
?>
<!doctype html>
<html lang="vi">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <meta name="theme-color" content="#f4f1e8">
    <title>Kotoba Quest · Ghép chữ tiếng Nhật</title>
    <link rel="stylesheet" href="style.css?v=<?= filemtime(__DIR__ . '/style.css') ?>">
    <script src="game.js?v=<?= filemtime(__DIR__ . '/game.js') ?>" defer></script>
</head>
<body>
<header class="topbar">
    <div class="brand">
        <span class="brand-icon" lang="ja">あ</span>
        <span>Kotoba Quest</span>
    </div>
    <button class="sound-toggle" id="sound" type="button" aria-label="Âm thanh" aria-pressed="true" hidden>
        <span class="sound-icon" aria-hidden="true">♪</span>
        <span id="sound-label" aria-hidden="true">Âm thanh bật</span>
    </button>
</header>

<main id="game-view">
<?php if ($playing): ?>
    <section class="game card<?= $challenge ? ' challenge' : '' ?>" aria-labelledby="stage-title">
        <div class="stage">
            <div>
                <span class="eyebrow">Chủ đề · Trái cây</span>
                <h1 id="stage-title"><?= $challenge ? 'Ải thách đấu' : 'Ải phiêu lưu' ?></h1>
            </div>
            <span class="counter">Câu <strong><?= $progress ?>/<?= $total ?></strong></span>
        </div>
        <div class="progress" role="progressbar" aria-label="Câu hiện tại" aria-valuenow="<?= $progress ?>" aria-valuemin="0" aria-valuemax="<?= $total ?>">
            <?php for ($i = 1; $i <= $total; $i++): ?>
                <span class="<?= $i < $progress || ($i === $progress && $correct) ? 'passed' : ($i === $progress ? 'current' : '') ?>"></span>
            <?php endfor; ?>
        </div>

        <div class="picture<?= $correct ? ' solved' : '' ?>">
            <span class="spark left" aria-hidden="true">✦</span>
            <span class="fruit" role="img" aria-label="<?= h($word['meaning']) ?>"><?= h($word['glyph']) ?></span>
            <span class="spark right" aria-hidden="true">✧</span>
            <?php if ($correct): ?>
                <div class="celebration" aria-hidden="true">
                    <?php for ($piece = 0; $piece < 8; $piece++): ?>
                        <i style="--piece:<?= $piece ?>"></i>
                    <?php endfor; ?>
                </div>
            <?php endif; ?>
            <?php if (!$challenge): ?>
                <div class="reading">Cách đọc <strong><?= h($word['reading']) ?></strong></div>
            <?php endif; ?>
        </div>

        <form method="post" id="round-form" data-length="<?= $game['length'] ?>" data-locked="<?= $correct ? 'true' : 'false' ?>">
            <input type="hidden" name="token" value="<?= h($token) ?>">
            <h2 id="answer-title">Ghép từ tiếng Nhật</h2>
            <?php if (!$correct): ?>
                <p class="play-tip">Kéo chữ vào hàng đáp án để tự điền ô trống tiếp theo.</p>
            <?php endif; ?>
            <div class="slots<?= $wrong ? ' shake' : '' ?><?= $correct ? ' solved-slots' : '' ?>" id="slots" aria-labelledby="answer-title">
                <?php for ($i = 0; $i < $game['length']; $i++):
                    $tileIndex = $game['selected'][$i] ?? null;
                    $hasTile = $tileIndex !== null; ?>
                    <button type="button" class="slot<?= $hasTile ? ' filled' : '' ?>" data-position="<?= $i ?>"
                        aria-label="<?= $hasTile ? 'Bỏ chữ ' . h($game['tiles'][$tileIndex]) : 'Ô chữ ' . ($i + 1) ?>"
                        <?= !$hasTile || $correct ? 'disabled' : '' ?>><?= $hasTile ? h($game['tiles'][$tileIndex]) : '' ?></button>
                <?php endfor; ?>
            </div>
            <div id="selection">
                <?php foreach ($game['selected'] as $index): ?>
                    <input type="hidden" name="selection[]" value="<?= $index ?>">
                <?php endforeach; ?>
            </div>
            <?php if (!$correct): ?>
                <div class="tiles" id="tiles" aria-label="Các chữ để ghép">
                    <?php foreach ($game['tiles'] as $index => $letter): ?>
                        <button type="button" class="tile" lang="ja" data-index="<?= $index ?>" data-letter="<?= h($letter) ?>"
                            <?= in_array($index, $game['selected'], true) ? 'disabled' : '' ?>><?= h($letter) ?></button>
                    <?php endforeach; ?>
                </div>
            <?php endif; ?>
            <?php if ($correct): ?>
                <p class="feedback success" role="status">Chính xác! <strong lang="ja"><?= h($word['answer']) ?></strong> · <?= h($word['reading']) ?> · <?= h($word['meaning']) ?></p>
            <?php elseif ($wrong): ?>
                <p class="feedback retry" id="retry" role="status">Chưa đúng. Sắp xếp lại các chữ rồi thử lại nhé.</p>
            <?php endif; ?>
            <div class="actions">
                <?php if ($correct): ?>
                    <button class="primary" type="submit" name="action" value="next"><?= $progress < $total ? 'Câu tiếp theo' : ($challenge ? 'Xem kết quả' : 'Hoàn thành ải phiêu lưu') ?> <span aria-hidden="true">→</span></button>
                <?php else: ?>
                    <button class="secondary" type="button" id="clear" <?= $game['selected'] === [] ? 'disabled' : '' ?>>Xóa chữ</button>
                    <button class="primary" type="submit" name="action" value="check" id="check" <?= count($game['selected']) < $game['length'] ? 'disabled' : '' ?>>Kiểm tra <span aria-hidden="true">→</span></button>
                <?php endif; ?>
            </div>
            <noscript><p>Bật JavaScript để chọn và sắp xếp chữ.</p></noscript>
        </form>
    </section>

<?php else: ?>
    <section class="intro card" aria-labelledby="main-title">
        <?php if ($phase === 'home'): ?>
            <div class="cover" aria-hidden="true">
                <span class="cover-star one">✦</span><span class="cover-star two">✧</span>
                <span class="cover-tile first" lang="ja">こ</span>
                <span class="cover-tile middle" lang="ja">と</span>
                <span class="cover-tile last" lang="ja">ば</span>
            </div>
            <span class="eyebrow">Học tiếng Nhật qua hình ảnh</span>
            <h1 id="main-title">Kotoba Quest</h1>
            <p>Nhìn hình, tìm chữ và ghép thành từ tiếng Nhật.</p>
            <div class="mode-list">
                <div><strong>Ải phiêu lưu</strong><span>Xem hình và dùng gợi ý cách đọc để học từ mới.</span></div>
                <div><strong>Ải thách đấu</strong><span>Nhìn hình và nhớ lại những từ vừa học.</span></div>
            </div>
            <form method="post">
                <input type="hidden" name="token" value="<?= h($token) ?>">
                <button class="primary" name="action" value="start">Bắt đầu phiêu lưu <span aria-hidden="true">→</span></button>
            </form>
        <?php elseif ($phase === 'transition'): ?>
            <div class="medal" aria-hidden="true">🌟</div>
            <span class="eyebrow">Hoàn thành ải phiêu lưu</span>
            <h1 id="main-title">Sẵn sàng thách đấu?</h1>
            <p>Bạn đã học <?= $total ?> từ về trái cây. Ở ải này, hãy nhìn hình và tự nhớ cách ghép từ.</p>
            <form method="post">
                <input type="hidden" name="token" value="<?= h($token) ?>">
                <button class="primary" name="action" value="challenge">Vào ải thách đấu <span aria-hidden="true">→</span></button>
            </form>
        <?php else: ?>
            <div class="medal" aria-hidden="true">🏆</div>
            <span class="eyebrow">Hoàn thành ải thách đấu</span>
            <h1 id="main-title"><?= $game['score'] ?>/<?= $total ?> từ</h1>
            <p>Bạn đã ghép đúng <?= $game['score'] ?> từ ngay lần thử đầu tiên.</p>
            <form method="post">
                <input type="hidden" name="token" value="<?= h($token) ?>">
                <button class="primary" name="action" value="start">Chơi lại <span aria-hidden="true">↻</span></button>
            </form>
        <?php endif; ?>
    </section>
<?php endif; ?>
</main>
</body>
</html>
