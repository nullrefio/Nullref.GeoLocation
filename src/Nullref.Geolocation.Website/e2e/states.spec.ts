import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test('lists the states and filters them', async ({ page }) => {
  await mockApi(page)
  await page.goto('/states')
  const georgia = page.getByRole('link', { name: /Georgia/ })
  await expect(georgia).toHaveAttribute('href', '/lookup?mode=city&state=GA')
  await expect(page.getByRole('link', { name: /Texas/ })).toBeVisible()

  await page.getByLabel('Filter').fill('tex')
  await expect(georgia).toHaveCount(0)
  await expect(page.getByRole('link', { name: /Texas/ })).toBeVisible()

  await page.getByLabel('Filter').fill('zzz')
  await expect(page.getByText(/No state matches/)).toBeVisible()
})

test('a state opens the city lookup for it', async ({ page }) => {
  await mockApi(page)
  await page.goto('/states')
  await page.getByRole('link', { name: /Georgia/ }).click()
  await expect(page).toHaveURL(/\/lookup\?mode=city&state=GA/)
})

test('shows an error with retry when the API is down', async ({ page }) => {
  await mockApi(page, { states: 503 })
  await page.goto('/states')
  await expect(page.getByRole('heading', { name: 'Could not load the states' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Try again' })).toBeVisible()
})
