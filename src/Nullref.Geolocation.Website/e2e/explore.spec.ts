import { expect, test, type Page } from '@playwright/test'
import { mockApi } from './mockApi'

const rowsOf = (page: Page) => page.getByRole('table').locator('tbody tr')

test('loads every state, ranks the counties by population and shows the map', async ({ page }) => {
  await mockApi(page)
  await page.goto('/explore')
  await expect(page.getByText(/25 counties · /)).toBeVisible()
  await expect(page.locator('.leaflet-container')).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Ranked by population' })).toBeVisible()
  await expect(rowsOf(page).first()).toContainText('Harris County, TX')
  await expect(rowsOf(page).nth(1)).toContainText('Dallas County, TX')
})

test.describe('ranked grid', () => {
  test('is bordered and shows 10 rows per page', async ({ page }) => {
    await mockApi(page)
    await page.goto('/explore')
    await expect(rowsOf(page)).toHaveCount(10)
    const box = page.locator('.table-bordered')
    await expect(box).toBeVisible()
    const style = await box.evaluate((el) => {
      const s = getComputedStyle(el)
      return { width: s.borderTopWidth, style: s.borderTopStyle }
    })
    expect(style).toEqual({ width: '1px', style: 'solid' })
  })

  test('pages forward and back with a rank that continues across pages', async ({ page }) => {
    await mockApi(page)
    await page.goto('/explore')
    const pager = page.getByRole('navigation', { name: 'County pages' })
    const status = pager.getByRole('status')
    await expect(status).toContainText('Page 1 of 3')
    await expect(pager.getByRole('button', { name: 'Previous' })).toBeDisabled()

    await pager.getByRole('button', { name: 'Next' }).click()
    await expect(status).toContainText('Page 2 of 3')
    await expect(status).toContainText('11–20 of 25')
    await expect(rowsOf(page).first().getByRole('cell').first()).toHaveText('11')

    await pager.getByRole('button', { name: 'Next' }).click()
    await expect(status).toContainText('21–25 of 25')
    await expect(rowsOf(page)).toHaveCount(5)
    await expect(pager.getByRole('button', { name: 'Next' })).toBeDisabled()

    await pager.getByRole('button', { name: 'Previous' }).click()
    await expect(status).toContainText('Page 2 of 3')
  })

  test('goes back to page 1 when a filter changes the list', async ({ page }) => {
    await mockApi(page)
    await page.goto('/explore')
    const pager = page.getByRole('navigation', { name: 'County pages' })
    await pager.getByRole('button', { name: 'Next' }).click()
    await expect(pager.getByRole('status')).toContainText('Page 2')
    await page.getByLabel('State').selectOption('TX')
    await expect(rowsOf(page)).toHaveCount(2)
    await expect(pager.getByRole('status')).toContainText('Page 1 of 1')
    await expect(pager.getByRole('button', { name: 'Next' })).toBeDisabled()
  })

  test('a county in the grid links to its page', async ({ page }) => {
    await mockApi(page)
    await page.goto('/explore')
    await rowsOf(page)
      .filter({ hasText: 'Fulton County, GA' })
      .getByRole('link', { name: 'Fulton County, GA' })
      .click()
    await expect(page).toHaveURL(/\/county\/13121$/)
  })
})

test('colouring by hazard changes the ranking heading and keeps the choice in the URL', async ({
  page,
}) => {
  await mockApi(page)
  await page.goto('/explore')
  await page.getByLabel('Colour by').selectOption('risk')
  await expect(page).toHaveURL(/metric=risk/)
  await expect(page.getByRole('heading', { name: /^Ranked by/ })).not.toHaveText(
    'Ranked by population',
  )
})

test('filters by hazard rating and by name', async ({ page }) => {
  await mockApi(page)
  await page.goto('/explore')
  await page.getByLabel('Hazard rating').selectOption('Very High')
  await expect(page.getByText(/2 counties · /)).toBeVisible()
  await page.getByLabel('Hazard rating').selectOption('')
  await page.getByLabel('County or metro name').fill('Dallas')
  await expect(page.getByText(/1 counties · /)).toBeVisible()
  await expect(rowsOf(page)).toHaveCount(1)
})

test('starts from the filters in the URL and says when nothing matches', async ({ page }) => {
  await mockApi(page)
  await page.goto('/explore?state=GA&q=zzz')
  await expect(page.getByRole('heading', { name: 'No counties match' })).toBeVisible()
  await expect(page.getByLabel('State')).toHaveValue('GA')
  await expect(page.getByLabel('County or metro name')).toHaveValue('zzz')
})

test('reports states that failed to load', async ({ page }) => {
  await mockApi(page, { counties: 503 })
  await page.goto('/explore')
  await expect(page.getByRole('heading', { name: 'Some states did not load' })).toBeVisible()
})
