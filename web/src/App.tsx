import { Navigate, Outlet, Route, Routes, useLocation } from 'react-router'
import { ApiError } from '@/api/client'
import { CALLBACK_PATH } from '@/auth/cognito'
import { savedDestination } from '@/auth/destination'
import { useAccount } from '@/auth/useAccount'
import { PhoneFrame } from '@/components/layout/PhoneFrame'
import { TabBar } from '@/components/layout/TabBar'
import { ErrorState, Loading, OfflineBanner } from '@/components/ui/States'
import { useOnline } from '@/lib/useOnline'
import { AccountScreen } from '@/screens/AccountScreen'
import { ListDetailScreen } from '@/screens/ListDetailScreen'
import { ListsHomeScreen } from '@/screens/ListsHomeScreen'
import { ListTypesScreen } from '@/screens/ListTypesScreen'
import { NewListScreen } from '@/screens/NewListScreen'
import { NotApprovedScreen } from '@/screens/NotApprovedScreen'
import { PrivacyScreen } from '@/screens/PrivacyScreen'
import { ReportScreen } from '@/screens/ReportScreen'
import { SharedWithScreen } from '@/screens/SharedWithScreen'
import { SignInScreen, type SignInState } from '@/screens/SignInScreen'
import { TodayScreen } from '@/screens/TodayScreen'
import { TypeCategoriesScreen } from '@/screens/TypeCategoriesScreen'

/** Shows its routes only to people who are signed in and approved. */
function RequireAccount() {
  const { data: account, error, isPending, refetch } = useAccount()
  const { pathname } = useLocation()

  if (isPending) return <Loading />
  if (error instanceof ApiError && error.isNotApproved) {
    return <NotApprovedScreen onCheckAgain={() => void refetch()} />
  }
  if (error) {
    return (
      <div className="flex flex-1 flex-col justify-center px-5">
        <ErrorState error={error} onRetry={() => void refetch()} />
      </div>
    )
  }
  if (account) return <Outlet />

  // Coming back from Google without a session means that it was cancelled, or went wrong.
  const state: SignInState = pathname === CALLBACK_PATH ? { failed: true } : { from: pathname }
  return <Navigate to="/signin" replace state={state} />
}

function TabLayout() {
  return (
    <>
      <Outlet />
      <TabBar />
    </>
  )
}

export function App() {
  const online = useOnline()

  return (
    <PhoneFrame>
      {!online && <OfflineBanner />}

      <Routes>
        <Route path="/signin" element={<SignInScreen />} />
        <Route path="/privacy" element={<PrivacyScreen />} />

        <Route element={<RequireAccount />}>
          <Route path={CALLBACK_PATH} element={<Navigate to={savedDestination()} replace />} />

          <Route element={<TabLayout />}>
            <Route path="/lists" element={<ListsHomeScreen />} />
            <Route path="/today" element={<TodayScreen />} />
            <Route path="/types" element={<ListTypesScreen />} />
          </Route>

          <Route path="/account" element={<AccountScreen />} />
          <Route path="/report" element={<ReportScreen />} />
          <Route path="/lists/new" element={<NewListScreen />} />
          <Route path="/lists/:listId" element={<ListDetailScreen />} />
          <Route path="/lists/:listId/members" element={<SharedWithScreen />} />
          <Route path="/types/:listTypeId" element={<TypeCategoriesScreen />} />
        </Route>

        <Route path="*" element={<Navigate to="/lists" replace />} />
      </Routes>
    </PhoneFrame>
  )
}
