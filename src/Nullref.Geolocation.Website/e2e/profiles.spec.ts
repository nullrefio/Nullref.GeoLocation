import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test.describe('ZIP profile', () => {
  test('shows the profile next to the state and national figures, with the margin of error', async ({
    page,
  }) => {
    await mockApi(page)
    await page.goto('/zip/30301')
    await expect(page.getByRole('heading', { name: 'ZIP code 30301' })).toBeVisible()
    await expect(page.getByText('34.5', { exact: true })).toBeVisible()
    await expect(page.getByText('37.1', { exact: true })).toBeVisible()
    await expect(page.getByText('39.1', { exact: true })).toBeVisible()
    await expect(page.getByText(/± \$25,000 \(imprecise\)/)).toBeVisible()
    await expect(page.getByText('12.3%')).toBeVisible()
  })

  test('explains when a ZIP has no profile', async ({ page }) => {
    await mockApi(page)
    await page.goto('/zip/30375')
    await expect(
      page.getByRole('heading', { name: 'No demographic profile for this ZIP' }),
    ).toBeVisible()
  })
})

test.describe('city profile', () => {
  test('shows the profile and the Wikidata details for the city in the URL', async ({ page }) => {
    await mockApi(page)
    await page.goto('/city/GA/Atlanta')
    await expect(page.getByRole('heading', { name: 'Atlanta, GA' })).toBeVisible()
    await expect(page.getByText('$61,000')).toBeVisible()
    await expect(page.getByText('capital of Georgia')).toBeVisible()
    await expect(page.getByRole('link', { name: /Wikipedia/ })).toHaveAttribute(
      'href',
      'https://en.wikipedia.org/wiki/Atlanta',
    )
    await expect(page.getByText(/County seat of Fulton County/)).toBeVisible()
  })
})
