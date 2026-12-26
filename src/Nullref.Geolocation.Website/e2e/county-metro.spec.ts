import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test.describe('county page', () => {
  test('shows the facts, hazards and the other counties in its metro area', async ({ page }) => {
    await mockApi(page)
    await page.goto('/county/13121')
    await expect(page.getByRole('heading', { name: 'Fulton County, GA' })).toBeVisible()
    await expect(page.getByText('1,066,710')).toBeVisible()
    await expect(page.getByText('526.7 sq mi')).toBeVisible()
    await expect(page.getByText('Relatively High').first()).toBeVisible()
    await expect(page.getByText('Tornado')).toBeVisible()
    await page.getByRole('link', { name: /DeKalb County/ }).click()
    await expect(page).toHaveURL(/\/county\/13089$/)
  })

  test('says so when the county does not exist', async ({ page }) => {
    await mockApi(page)
    await page.goto('/county/00000')
    await expect(page.getByRole('heading', { name: 'No such county' })).toBeVisible()
  })

  test('shows an error with retry when the API is down', async ({ page }) => {
    await mockApi(page, { 'county/13121': 503 })
    await page.goto('/county/13121')
    await expect(page.getByRole('heading', { name: 'Could not load the county' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Try again' })).toBeVisible()
  })
})

test.describe('metro page', () => {
  test('shows the metro area, its map and its counties', async ({ page }) => {
    await mockApi(page)
    await page.goto('/metro/12060')
    await expect(
      page.getByRole('heading', { name: 'Atlanta-Sandy Springs-Alpharetta, GA' }),
    ).toBeVisible()
    await expect(page.getByText(/6,411,149 people \(2025\)/)).toBeVisible()
    await expect(page.locator('.leaflet-container')).toBeVisible()
    const fulton = page.getByRole('table').getByRole('link', { name: 'Fulton County, GA' })
    await expect(fulton).toHaveAttribute('href', '/county/13121')
  })

  test('says so when the metro area does not exist', async ({ page }) => {
    await mockApi(page)
    await page.goto('/metro/00000')
    await expect(page.getByRole('heading', { name: 'No such metro area' })).toBeVisible()
  })
})
