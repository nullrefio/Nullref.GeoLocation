import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test.beforeEach(async ({ page }) => {
  await mockApi(page)
})

test('the header navigates to every main page', async ({ page }) => {
  await page.goto('/')
  const nav = page.getByRole('navigation', { name: 'Main' })
  await nav.getByRole('link', { name: 'Lookup' }).click()
  await expect(page).toHaveURL(/\/lookup$/)
  await nav.getByRole('link', { name: 'Explore' }).click()
  await expect(page).toHaveURL(/\/explore$/)
  await nav.getByRole('link', { name: 'Compare' }).click()
  await expect(page).toHaveURL(/\/compare$/)
  await nav.getByRole('link', { name: 'States' }).click()
  await expect(page).toHaveURL(/\/states$/)
  await page.getByRole('link', { name: 'GeoLocation Lookup' }).first().click()
  await expect(page).toHaveURL(/\/$/)
})

test('the API link opens the Swagger UI in a new tab safely', async ({ page }) => {
  await page.goto('/')
  const api = page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'API' })
  await expect(api).toHaveAttribute('href', '/api/swagger')
  await expect(api).toHaveAttribute('target', '_blank')
  await expect(api).toHaveAttribute('rel', 'noopener noreferrer')
})

test('the footer links to the data sources', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('link', { name: 'Data sources' }).click()
  await expect(page).toHaveURL(/\/sources$/)
})

test('the theme toggle flips the theme and remembers it after a reload', async ({ page }) => {
  await page.goto('/')
  const html = page.locator('html')
  const toggle = page.getByRole('button', { name: 'Dark mode' })
  const before = await html.getAttribute('data-theme')
  await toggle.click()
  const after = await html.getAttribute('data-theme')
  expect(after).not.toBe(before)
  await page.reload()
  await expect(html).toHaveAttribute('data-theme', after!)
})

test('an unknown address shows the not-found page', async ({ page }) => {
  await page.goto('/nowhere/at/all')
  await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible()
  await page.getByRole('link', { name: 'Go home' }).click()
  await expect(page).toHaveURL(/\/$/)
})

test('the skip link jumps to the main content', async ({ page }) => {
  await page.goto('/')
  await page.keyboard.press('Tab')
  const skip = page.getByRole('link', { name: 'Skip to content' })
  await expect(skip).toBeFocused()
  await skip.press('Enter')
  await expect(page).toHaveURL(/#main$/)
})
