const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const dotenv = require('dotenv');

test('updated dotenv preserves Windows paths, quoted values and environment precedence', () => {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'hugo-utils-env-'));
    const file = path.join(directory, 'settings.env');
    try {
        fs.writeFileSync(file, [
            'LOL_PATH="C:\\Program Files\\Riot Games\\LeagueClient.exe"',
            'POROFESSOR_PATH="D:\\Apps #1\\launcher=stable.exe"',
            'KASA_AIRE_MAC=""',
            'MENU_NO_IDLE="false"'
        ].join('\r\n'));
        const environment = { MENU_NO_IDLE: 'true' };
        const result = dotenv.config({ path: file, processEnv: environment, quiet: true });
        assert.equal(result.error, undefined);
        assert.equal(environment.LOL_PATH, 'C:\\Program Files\\Riot Games\\LeagueClient.exe');
        assert.equal(environment.POROFESSOR_PATH, 'D:\\Apps #1\\launcher=stable.exe');
        assert.equal(environment.KASA_AIRE_MAC, '');
        assert.equal(environment.MENU_NO_IDLE, 'true');
        assert.equal(result.parsed.MENU_NO_IDLE, 'false');
    } finally {
        fs.unlinkSync(file);
        fs.rmdirSync(directory);
    }
});
