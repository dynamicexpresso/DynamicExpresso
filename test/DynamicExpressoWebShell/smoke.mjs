import assert from 'node:assert/strict';
import { chromium } from 'playwright-core';

const browser = await chromium.launch({ channel: 'chrome' });
try {
	const context = await browser.newContext();
	const page = await context.newPage();
	await page.goto('http://127.0.0.1:5184/DynamicExpresso/');
	const input = page.getByLabel('Expression');
	await input.waitFor();
	assert.match(await page.locator('h1').innerText(), /v2\.20\.2/);

	// Once loaded, evaluation must not rely on an API or send commands anywhere.
	const requests = [];
	page.on('request', request => requests.push(request.url()));
	async function run(expression) {
		await input.fill(expression);
		await input.press('Enter');
		await page.waitForFunction(() => document.querySelector('input').value === '');
		return page.locator('pre').first().textContent();
	}

	await page.getByRole('button', { name: 'Math.Sqrt(81)' }).click();
	assert.equal(await input.inputValue(), 'Math.Sqrt(81)');
	assert.equal(await run(await input.inputValue()), '9');
	assert.match(await run('1 +'), /^Error:/);
	assert.equal(await run('null'), 'null');
	assert.equal(await run('Commands.Count'), '4');
	const commands = JSON.parse(await run('Commands.GetLastCommands()'));
	assert.equal(commands[0].Expression, 'Math.Sqrt(81)');
	await input.fill('draft');
	await input.press('ArrowUp');
	assert.equal(await input.inputValue(), 'Commands.GetLastCommands()');
	await input.press('ArrowDown');
	assert.equal(await input.inputValue(), 'draft');
	await input.fill('1'.repeat(201));
	assert.ok(await page.locator('.run').isDisabled());
	assert.equal(await run('x = 21'), '21');
	assert.equal(await run('x * 2'), '42');
	assert.equal(await run('x=x+1'), '22');
	assert.equal(await run('ready = x == 22'), 'true');
	assert.equal(await run('!ready'), 'false');
	assert.equal(await run('name = "a=b"'), '"a=b"');
	assert.equal(await run('name.Length'), '3');
	assert.match(await run('Commands = 0'), /^Error:/);
	assert.match(await run('true = false'), /^Error:/);
	assert.equal(await run('date = new DateTime(2024, 2, 28)'), '"2024-02-28T00:00:00"');
	assert.equal(await run('date.AddDays(1).Day'), '29');
	assert.deepEqual(JSON.parse(await run('letters = "abc".ToCharArray()')), ['a', 'b', 'c']);
	assert.equal(await run('letters.Length'), '3');
	assert.equal(await run('nothing = null'), 'null');
	assert.equal(await run('nothing == null'), 'true');
	assert.match(await run('t = typeof(double)'), /JSON preview unavailable/);
	assert.equal(await run('t.Name'), '"Double"');
	assert.match(await run('t.Assembly'), /^Error:/);
	assert.match(await run('x ='), /^Error:/);
	assert.match(await run('x = 1 +'), /^Error:/);
	assert.equal(await run('x == 22'), 'true');
	assert.equal(await run('x'), '22');
	await page.getByText('Clear session').click();
	assert.equal(await page.locator('article').count(), 0);
	assert.equal(await run('Commands.Count'), '1');
	assert.match(await run('x'), /^Error:/);
	assert.equal(await run("typeof(double).Name"), '"Double"');
	assert.match(await run("typeof(double).Assembly"), /^Error:/);
	assert.equal(await run("Commands.Clear()"), "null");
	assert.equal(JSON.parse(await run("Commands.GetLastCommands()")).length, 1);
	for (let i = 0; i < 51; i++)
		await run(String(i));
	assert.equal(await page.locator("article").count(), 50);
	assert.equal(JSON.parse(await run("Commands.GetLastCommands()"))[0].Expression, "2");
	assert.equal(await run('x = 7'), '7');
	assert.deepEqual(requests, []);

	const other = await context.newPage();
	await other.setViewportSize({ width: 360, height: 740 });
	await other.goto(page.url());
	await other.getByLabel('Expression').fill('Commands.Count');
	await other.getByLabel('Expression').press('Enter');
	assert.equal(await other.locator('pre').innerText(), '1');
	await other.getByLabel('Expression').fill('x');
	await other.getByLabel('Expression').press('Enter');
	assert.match(await other.locator('pre').first().innerText(), /^Error:/);
	assert.ok(await other.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
} finally {
	await browser.close();
}
