import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test('starts with a prompt and examples and calls no lookup endpoint', async ({ page }) => {
  const { calls } = await mockApi(page)
  await page.goto('/lookup')
  await expect(page.getByRole('heading', { name: 'Try one of these' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Atlanta, GA' })).toHaveAttribute(
    'href',
    '/lookup?mode=city&city=Atlanta&state=GA',
  )
  expect(calls.every((c) => c.startsWith('states'))).toBe(true)
})

test('a city lookup in the URL shows the match, nearby ZIPs and the request made', async ({
  page,
}) => {
  await mockApi(page)
  await page.goto('/lookup?mode=city&city=Atlanta&state=GA')
  await expect(page.getByRole('heading', { name: 'Atlanta, GA' })).toBeVisible()
  await expect(page.locator('dd', { hasText: 'Georgia (GA)' })).toBeVisible()
  await expect(page.getByText('33.7490')).toBeVisible()

  const nearby = page.getByRole('region', { name: 'Nearby ZIP codes' })
  await expect(nearby.getByText('1 other ZIP codes within 25 miles')).toBeVisible()
  await expect(nearby.getByRole('link', { name: /30060/ })).toHaveAttribute(
    'href',
    '/lookup?mode=zip&zip=30060',
  )
  await expect(nearby.getByRole('link', { name: /30301/ })).toHaveCount(0)
  // the request panel is collapsed, so check its text rather than its visibility
  await expect(page.locator('pre code').first()).toContainText('city-state?city=Atlanta&state=GA')
})

test('runs a ZIP lookup from the form', async ({ page }) => {
  await mockApi(page)
  await page.goto('/lookup')
  await page.getByRole('radio', { name: 'ZIP code' }).check()
  await page.getByRole('textbox', { name: 'ZIP code' }).fill('30301')
  await page.getByRole('button', { name: 'Look up' }).click()
  await expect(page).toHaveURL(/mode=zip&zip=30301/)
  await expect(page.getByRole('heading', { name: 'Atlanta, GA' })).toBeVisible()
})

test('changing the radius asks the API for it', async ({ page }) => {
  const { calls } = await mockApi(page)
  await page.goto('/lookup?mode=zip&zip=30301')
  await expect(page.getByRole('region', { name: 'Nearby ZIP codes' })).toBeVisible()
  await page.getByLabel('Radius').selectOption('50')
  await expect(page.getByText(/within 50 miles/)).toBeVisible()
  expect(calls.some((c) => c.includes('radiusMiles=50'))).toBe(true)
})

test('shows the map for a found ZIP', async ({ page }) => {
  await mockApi(page)
  await page.goto('/lookup?mode=zip&zip=30301')
  await expect(page.locator('.leaflet-container')).toBeVisible()
})

test('type-ahead suggestions can be picked with the keyboard', async ({ page }) => {
  await mockApi(page)
  await page.goto('/')
  const box = page.getByRole('combobox')
  await box.fill('atl')
  await expect(page.getByRole('option', { name: /Atlanta, GA 30301/ })).toBeVisible()
  await box.press('ArrowDown')
  await box.press('Enter')
  await expect(box).toHaveValue(/Atlanta/)
})

test('says so when nothing matches instead of showing a result', async ({ page }) => {
  await mockApi(page)
  await page.goto('/lookup?mode=zip&zip=00000')
  await expect(page.getByRole('heading', { name: 'No match found' })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Atlanta, GA' })).toHaveCount(0)
})

test('shows the error and a retry when the API fails, with no stub data', async ({ page }) => {
  await mockApi(page, { zip: 500 })
  await page.goto('/lookup?mode=zip&zip=30301')
  await expect(page.getByRole('heading', { name: 'The lookup failed' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Try again' })).toBeVisible()
  await expect(page.locator('.result-zip')).toHaveCount(0)
})

test('explains an incomplete URL without calling the API', async ({ page }) => {
  const { calls } = await mockApi(page)
  await page.goto('/lookup?mode=zip&zip=12')
  await expect(page.getByRole('heading', { name: 'That lookup is incomplete' })).toBeVisible()
  expect(calls.some((c) => c.startsWith('zip?'))).toBe(false)
})
